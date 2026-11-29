using Microsoft.AspNetCore.SignalR;
using Ruth.Modules.Tenancy.Contracts.Hosts;
using Ruth.SharedKernel.Tenancy;

namespace Ruth.Host.Middleware;

/// <summary>
/// Seals the SignalR connection handshake's <see cref="TenantExecutionState" /> and restores + validates it
/// across every hub method invocation.
/// </summary>
internal sealed class TenantSignalRHubFilter : IHubFilter
{
    public const string ConnectionTenantStateItemKey = "Stealth.SignalR.TenantExecutionState";
    public const string ConnectionHostKindItemKey = "Stealth.SignalR.HostKind";

    public async Task OnConnectedAsync(
        HubLifetimeContext context,
        Func<HubLifetimeContext, Task> next
    )
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var httpContext = context.Context.GetHttpContext();
        var handshakeState = AmbientTenantContext.CurrentState;
        var hostKind = ResolveHandshakeHostKind(httpContext, handshakeState);
        ValidateHandshakeConnection(hostKind, handshakeState);

        EnsureSameOriginWebSocketRequest(httpContext);
        TenantCircuitState.ValidatePrincipalAgainstExecutionState(
            context.Context.User,
            hostKind,
            handshakeState
        );

        context.Context.Items[ConnectionTenantStateItemKey] = handshakeState;
        context.Context.Items[ConnectionHostKindItemKey] = hostKind;
        using var principalScope = AmbientCircuitSecurityContext.BeginScope(context.Context.User);
        await next(context);
    }

    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next
    )
    {
        ArgumentNullException.ThrowIfNull(invocationContext);
        ArgumentNullException.ThrowIfNull(next);

        var (hostKind, boundState) = GetBoundConnectionState(invocationContext.Context.Items);
        EnsureCompatibleAmbientState(hostKind, boundState, AmbientTenantContext.CurrentState);
        TenantCircuitState.ValidatePrincipalAgainstExecutionState(
            invocationContext.Context.User,
            hostKind,
            boundState
        );

        var prior = AmbientTenantContext.CurrentState;
        AmbientTenantContext.SetCurrent(boundState);
        using var principalScope = AmbientCircuitSecurityContext.BeginScope(
            invocationContext.Context.User
        );
        try
        {
            return await next(invocationContext);
        }
        finally
        {
            RestoreAmbientState(prior);
        }
    }

    private static ResolvedHostKind ResolveHandshakeHostKind(
        HttpContext? httpContext,
        TenantExecutionState handshakeState
    )
    {
        return httpContext?.Items.TryGetValue(
                TenantResolutionMiddleware.ResolvedHostItemKey,
                out var rawResolved
            ) == true
            && rawResolved is ResolvedHostResponse resolvedHost
                ? resolvedHost.Kind
            : handshakeState.IsPlatformOperatorHost ? ResolvedHostKind.PlatformOperator
            : !handshakeState.TenantId.IsEmpty ? ResolvedHostKind.TenantWorkspace
            : ResolvedHostKind.Unknown;
    }

    private static void ValidateHandshakeConnection(
        ResolvedHostKind hostKind,
        TenantExecutionState handshakeState
    )
    {
        switch (hostKind)
        {
            case ResolvedHostKind.TenantWorkspace
                when !handshakeState.TenantId.IsEmpty && !handshakeState.IsPlatformOperatorHost:
            case ResolvedHostKind.PlatformOperator
                when handshakeState.IsPlatformOperatorHost && handshakeState.TenantId.IsEmpty:
            case ResolvedHostKind.PlatformSignup
                when handshakeState == TenantExecutionState.Unresolved:
                return;
            case ResolvedHostKind.PlatformSignup:
            case ResolvedHostKind.PlatformOperator:
                throw new CrossTenantAccessException(
                    "SignalR hub connection execution scope does not match the resolved host plane."
                );
            case ResolvedHostKind.TenantWorkspace:
            case ResolvedHostKind.Unknown:
            default:
                throw new TenantContextRequiredException(
                    "SignalR hub connections require a resolved tenant, signup, or operator workspace."
                );
        }
    }

    private static (
        ResolvedHostKind HostKind,
        TenantExecutionState BoundState
    ) GetBoundConnectionState(IDictionary<object, object?> items)
    {
        if (
            !items.TryGetValue(ConnectionTenantStateItemKey, out var rawState)
            || rawState is not TenantExecutionState boundState
        )
        {
            throw new TenantContextRequiredException(
                "SignalR hub invocation cannot execute without a bound handshake tenant state."
            );
        }

        var hostKind =
            items.TryGetValue(ConnectionHostKindItemKey, out var rawKind)
            && rawKind is ResolvedHostKind boundKind
                ? boundKind
            : boundState.IsPlatformOperatorHost ? ResolvedHostKind.PlatformOperator
            : !boundState.TenantId.IsEmpty ? ResolvedHostKind.TenantWorkspace
            : ResolvedHostKind.Unknown;

        return
            hostKind == ResolvedHostKind.Unknown
            || (
                hostKind != ResolvedHostKind.PlatformSignup
                && boundState == TenantExecutionState.Unresolved
            )
            ? throw new TenantContextRequiredException(
                "SignalR hub invocation cannot execute without a bound handshake tenant state."
            )
            : (hostKind, boundState);
    }

    private static void EnsureCompatibleAmbientState(
        ResolvedHostKind hostKind,
        TenantExecutionState boundState,
        TenantExecutionState ambient
    )
    {
        if (ambient == TenantExecutionState.Unresolved)
        {
            return;
        }

        if (
            hostKind == ResolvedHostKind.PlatformSignup
            || ambient.TenantId != boundState.TenantId
            || ambient.IsPlatformOperatorHost != boundState.IsPlatformOperatorHost
        )
        {
            throw new CrossTenantAccessException(
                "SignalR hub invocation attempted to cross tenant workspace boundaries."
            );
        }
    }

    private static void RestoreAmbientState(TenantExecutionState prior)
    {
        if (prior == TenantExecutionState.Unresolved)
        {
            AmbientTenantContext.ClearCurrent();
        }
        else
        {
            AmbientTenantContext.SetCurrent(prior);
        }
    }

    private static void EnsureSameOriginWebSocketRequest(HttpContext? httpContext)
    {
        if (
            httpContext is null
            || !httpContext.Request.Headers.TryGetValue("Origin", out var originValues)
        )
        {
            return;
        }

        var rawOrigin = originValues.ToString().Trim();
        if (string.IsNullOrEmpty(rawOrigin))
        {
            return;
        }

        if (
            !Uri.TryCreate(rawOrigin, UriKind.Absolute, out var originUri)
            || !string.Equals(
                originUri.Host,
                httpContext.Request.Host.Host,
                StringComparison.OrdinalIgnoreCase
            )
            || (
                httpContext.Request.Host.Port.HasValue
                && !originUri.IsDefaultPort
                && originUri.Port != httpContext.Request.Host.Port.Value
            )
        )
        {
            throw new HubException("Cross-origin SignalR/WebSocket connections are forbidden.");
        }
    }
}
