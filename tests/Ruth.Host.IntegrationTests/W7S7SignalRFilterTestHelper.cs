using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Ruth.Host.Middleware;
using Ruth.Modules.Tenancy.Contracts.Hosts;
using Ruth.SharedKernel.Tenancy;
using Xunit;

namespace Ruth.Host.IntegrationTests;

internal static class W7S7SignalRFilterTestHelper
{
    public static async Task VerifySignalRHubFilterEnforcesHandshakeTenantAsync(
        TenantId tenantA,
        TenantId tenantB
    )
    {
        var filter = new TenantSignalRHubFilter();
        var items = new Dictionary<object, object?>();
        var callerCtx = new FakeHubCallerContext(
            items,
            W7S7CircuitAndSignalRTestHelper.BuildPrincipal(
                tenantA.Value.ToString("D"),
                isOperator: false
            )
        );
        var lifetimeCtx = new HubLifetimeContext(
            callerCtx,
            new ServiceCollection().BuildServiceProvider(),
            new DummyHub()
        );

        using (AmbientTenantContext.BeginUnresolvedScope())
        {
            _ = await Assert.ThrowsAsync<TenantContextRequiredException>(() =>
                filter.OnConnectedAsync(lifetimeCtx, static _ => Task.CompletedTask)
            );
        }

        using (AmbientTenantContext.BeginScope(tenantA, "alpha", TenantLifecycleStage.Live))
        {
            await filter.OnConnectedAsync(lifetimeCtx, static _ => Task.CompletedTask);
        }

        var invCtx = new HubInvocationContext(
            callerCtx,
            new ServiceCollection().BuildServiceProvider(),
            new DummyHub(),
            typeof(DummyHub).GetMethod(nameof(DummyHub.Ping))!,
            []
        );

        var observed = await filter.InvokeMethodAsync(invCtx, static _ =>
            ValueTask.FromResult<object?>(AmbientTenantContext.CurrentTenantId)
        );
        Assert.Equal(tenantA, observed);

        using (AmbientTenantContext.BeginScope(tenantB, "beta", TenantLifecycleStage.Live))
        {
            _ = await Assert.ThrowsAsync<CrossTenantAccessException>(async () =>
                _ = await filter.InvokeMethodAsync(invCtx, static _ =>
                    ValueTask.FromResult<object?>(null)
                )
            );
        }

        await VerifyPlatformSignupSignalRAsync(filter, tenantA);
        VerifyPlatformSignupCircuitBrandingSync();
    }

    private static DefaultHttpContext CreatePlatformSignupHttpContext()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Host = new HostString("localhost", 8080);
        httpContext.Items[TenantResolutionMiddleware.ResolvedHostItemKey] =
            new ResolvedHostResponse(
                ResolvedHostKind.PlatformSignup,
                TenantId.Empty,
                TenantSlug: null,
                OrganizationName: null,
                TenantLifecycleStage.Unresolved,
                "localhost"
            );
        return httpContext;
    }

    private static void VerifyPlatformSignupCircuitBrandingSync()
    {
        var httpContext = CreatePlatformSignupHttpContext();
        using (AmbientTenantContext.BeginUnresolvedScope())
        {
            var circuitState = new TenantCircuitState();
            var brandingState = new TenantWorkspaceBrandingState();
            var accessor = new HttpContextAccessor { HttpContext = httpContext };
            _ = new TenantCircuitHandler(
                circuitState,
                brandingState,
                httpContextAccessor: accessor
            );
            Assert.Equal(ResolvedHostKind.PlatformSignup, brandingState.HostKind);
            Assert.True(circuitState.IsBound);
            Assert.Equal(ResolvedHostKind.PlatformSignup, circuitState.HostKind);
        }
    }

    private static async Task VerifyPlatformSignupSignalRAsync(
        TenantSignalRHubFilter filter,
        TenantId tenantA
    )
    {
        var httpContext = CreatePlatformSignupHttpContext();
        var anonymousCaller = new FakeHubCallerContext(
            new Dictionary<object, object?>(),
            new ClaimsPrincipal(new ClaimsIdentity()),
            httpContext
        );
        var signupLifetime = new HubLifetimeContext(
            anonymousCaller,
            new ServiceCollection().BuildServiceProvider(),
            new DummyHub()
        );

        using (AmbientTenantContext.BeginUnresolvedScope())
        {
            await filter.OnConnectedAsync(signupLifetime, static _ => Task.CompletedTask);
        }

        var signupInvocation = new HubInvocationContext(
            anonymousCaller,
            new ServiceCollection().BuildServiceProvider(),
            new DummyHub(),
            typeof(DummyHub).GetMethod(nameof(DummyHub.Ping))!,
            []
        );
        var observedState = await filter.InvokeMethodAsync(signupInvocation, static _ =>
            ValueTask.FromResult<object?>(AmbientTenantContext.CurrentState)
        );
        Assert.Equal(TenantExecutionState.Unresolved, observedState);

        using (AmbientTenantContext.BeginScope(tenantA, "alpha", TenantLifecycleStage.Live))
        {
            _ = await Assert.ThrowsAsync<CrossTenantAccessException>(async () =>
                _ = await filter.InvokeMethodAsync(signupInvocation, static _ =>
                    ValueTask.FromResult<object?>(null)
                )
            );
        }

        await VerifyTenantPrincipalRejectedOnSignupHubAsync(filter, tenantA, httpContext);
    }

    private static async Task VerifyTenantPrincipalRejectedOnSignupHubAsync(
        TenantSignalRHubFilter filter,
        TenantId tenantA,
        HttpContext httpContext
    )
    {
        var tenantCallerOnSignup = new FakeHubCallerContext(
            new Dictionary<object, object?>(),
            W7S7CircuitAndSignalRTestHelper.BuildPrincipal(
                tenantA.Value.ToString("D"),
                isOperator: false
            ),
            httpContext
        );
        var badSignupLifetime = new HubLifetimeContext(
            tenantCallerOnSignup,
            new ServiceCollection().BuildServiceProvider(),
            new DummyHub()
        );
        using (AmbientTenantContext.BeginUnresolvedScope())
        {
            _ = await Assert.ThrowsAsync<CrossTenantAccessException>(() =>
                filter.OnConnectedAsync(badSignupLifetime, static _ => Task.CompletedTask)
            );
        }
    }

    private sealed class DummyHub : Hub
    {
        public static void Ping() { }
    }

    private sealed class FakeHubCallerContext : HubCallerContext
    {
        private readonly IDictionary<object, object?> _items;
        private readonly ClaimsPrincipal _user;
        private readonly FeatureCollection _features = new();

        public FakeHubCallerContext(
            IDictionary<object, object?> items,
            ClaimsPrincipal user,
            HttpContext? httpContext = null
        )
        {
            _items = items;
            _user = user;
            if (httpContext is not null)
            {
                _features.Set<IHttpContextFeature>(new FakeHttpContextFeature(httpContext));
            }
        }

        public override string ConnectionId => "conn-test";
        public override string? UserIdentifier => null;
        public override ClaimsPrincipal? User => _user;
        public override IDictionary<object, object?> Items => _items;
        public override IFeatureCollection Features => _features;
        public override CancellationToken ConnectionAborted => CancellationToken.None;

        public override void Abort() { }
    }

    private sealed class FakeHttpContextFeature(HttpContext? httpContext) : IHttpContextFeature
    {
        public HttpContext? HttpContext { get; set; } = httpContext;
    }
}
