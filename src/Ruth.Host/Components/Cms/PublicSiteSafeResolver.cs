using System.Data.Common;
using System.Net.Sockets;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.SharedKernel.Messaging;

namespace Ruth.Host.Components.Cms;

/// <summary>Safely resolves public CMS pages for root/catch-all routes, failing gracefully when DB is offline.</summary>
public sealed class PublicSiteSafeResolver(IQueryDispatcher queryDispatcher)
{
    public async Task<ResolvedCmsPageResponse?> TryResolveRootOrDomainAsync(
        string host,
        string? path,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var res = await queryDispatcher.QueryAsync<
                ResolveCmsPageQuery,
                ResolvedCmsPageResponse
            >(
                new ResolveCmsPageQuery(
                    Host: host,
                    SiteSlug: null,
                    Path: path,
                    IncludeUnpublished: false,
                    RequireRootOrDomainMatch: true
                ),
                cancellationToken
            );
            return res.IsSuccess ? res.Value : null;
        }
        catch (Exception ex)
            when (ex
                    is DbException
                        or SocketException
                        or TimeoutException
                        or InvalidOperationException
            )
        {
            return null;
        }
    }
}
