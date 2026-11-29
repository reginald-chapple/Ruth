using System.Security;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.SharedKernel.Messaging;

namespace Ruth.Modules.Cms.Slices;

internal static class W6S1CmsPublicEndpoints
{
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        MapPublicResolveAndQr(endpoints);
        MapPublicThemeAndRedirect(endpoints);
        MapPublicSeoEndpoints(endpoints);
    }

    private static void MapPublicResolveAndQr(IEndpointRouteBuilder endpoints)
    {
        var pub = endpoints.MapGroup("/api/cms/public").WithTags("CMS Public").AllowAnonymous();

        _ = pub.MapGet(
                "/resolve",
                static async (
                    string? siteSlug,
                    string? path,
                    HttpContext http,
                    IQueryDispatcher q,
                    CancellationToken ct
                ) =>
                {
                    var queryDict = http.Request.Query.ToDictionary(
                        static kv => kv.Key,
                        static kv => kv.Value.ToString(),
                        StringComparer.OrdinalIgnoreCase
                    );
                    var res = await q.QueryAsync<ResolveCmsPageQuery, ResolvedCmsPageResponse>(
                        new ResolveCmsPageQuery(http.Request.Host.Host, siteSlug, path, queryDict),
                        ct
                    );
                    return CmsHttpResultMapper.ToHttpResult(res);
                }
            )
            .WithName("ResolveCmsPublicPage");

        _ = pub.MapGet(
                "/shortlinks/{token}/qr.svg",
                static async (
                    string token,
                    HttpContext http,
                    IQueryDispatcher q,
                    CancellationToken ct
                ) =>
                {
                    var origin = $"{http.Request.Scheme}://{http.Request.Host}";
                    var res = await q.QueryAsync<GetShortLinkQrQuery, ShortLinkQrResponse>(
                        new GetShortLinkQrQuery(token, origin),
                        ct
                    );
                    return res.IsSuccess
                        ? Results.Content(res.Value.QrSvgMarkup, "image/svg+xml; charset=utf-8")
                        : CmsHttpResultMapper.ToProblem(res.PrimaryError);
                }
            )
            .WithName("GetCmsShortLinkQrSvg");
    }

    private static void MapPublicThemeAndRedirect(IEndpointRouteBuilder endpoints)
    {
        _ = endpoints
            .MapGet(
                "/api/cms/themes/{slug}.css",
                static async (string slug, IQueryDispatcher q, CancellationToken ct) =>
                {
                    var res = await q.QueryAsync<
                        GetCmsThemesQuery,
                        IReadOnlyList<CmsThemeResponse>
                    >(new GetCmsThemesQuery(IncludeInactive: false), ct);
                    if (res.IsFailure)
                    {
                        return CmsHttpResultMapper.ToProblem(res.PrimaryError);
                    }

                    var theme = res.Value.FirstOrDefault(t =>
                        string.Equals(t.Slug, slug, StringComparison.OrdinalIgnoreCase)
                    );
                    return theme is null
                        ? Results.NotFound()
                        : Results.Content(theme.RenderedCssBundle, "text/css; charset=utf-8");
                }
            )
            .WithTags("CMS Public")
            .AllowAnonymous()
            .WithName("GetCmsThemeCss");

        _ = endpoints
            .MapGet(
                "/go/{token}",
                static async (
                    string token,
                    HttpContext http,
                    ICommandDispatcher c,
                    CancellationToken ct
                ) =>
                {
                    var res = await c.SendAsync<ResolvePageShortLinkCommand, PageShortLinkResponse>(
                        new ResolvePageShortLinkCommand(token, http.Request.Host.Host),
                        ct
                    );
                    return res.IsSuccess
                        ? Results.Redirect(res.Value.TargetUrl, permanent: false)
                        : CmsHttpResultMapper.ToProblem(res.PrimaryError);
                }
            )
            .WithTags("CMS Public")
            .AllowAnonymous()
            .WithName("RedirectCmsShortLink");
    }

    private static void MapPublicSeoEndpoints(IEndpointRouteBuilder endpoints)
    {
        _ = endpoints
            .MapGet("/robots.txt", static (HttpContext http) =>
            {
                var origin = $"{http.Request.Scheme}://{http.Request.Host}";
                var content =
                    $"User-agent: *\nAllow: /\nDisallow: /admin/\nDisallow: /dashboard\nDisallow: /cms/preview/\nDisallow: /api/\nSitemap: {origin}/sitemap.xml\n";
                return Results.Content(content, "text/plain; charset=utf-8");
            })
            .WithTags("CMS Public")
            .AllowAnonymous()
            .WithName("GetCmsRobotsTxt");

        _ = endpoints
            .MapGet(
                "/sitemap.xml",
                static async (HttpContext http, IQueryDispatcher q, CancellationToken ct) =>
                {
                    var origin = $"{http.Request.Scheme}://{http.Request.Host}";
                    var xml = await BuildSitemapXmlAsync(origin, http.Request.Host.Host, q, ct);
                    return Results.Content(xml, "application/xml; charset=utf-8");
                }
            )
            .WithTags("CMS Public")
            .AllowAnonymous()
            .WithName("GetCmsSitemapXml");
    }

    private static async Task<string> BuildSitemapXmlAsync(
        string origin,
        string host,
        IQueryDispatcher q,
        CancellationToken ct
    )
    {
        var sb = new StringBuilder();
        _ = sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        _ = sb.Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");

        var resolved = await q.QueryAsync<ResolveCmsPageQuery, ResolvedCmsPageResponse>(
            new ResolveCmsPageQuery(Host: host, Path: string.Empty),
            ct
        );
        if (resolved.IsSuccess)
        {
            var pagesRes = await q.QueryAsync<GetCmsPagesQuery, IReadOnlyList<CmsPageResponse>>(
                new GetCmsPagesQuery(resolved.Value.Site.Id, IncludeUnpublished: false),
                ct
            );
            if (pagesRes.IsSuccess)
            {
                foreach (var page in pagesRes.Value)
                {
                    var route = page.Routes.Count > 0 ? page.Routes[0].Route : string.Empty;
                    if (route.Contains('{', StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var loc = string.IsNullOrEmpty(route) ? $"{origin}/" : $"{origin}/{route}";
                    _ = sb.Append("  <url><loc>")
                        .Append(SecurityElement.Escape(loc))
                        .Append("</loc></url>\n");
                }
            }
        }

        _ = sb.Append("</urlset>\n");
        return sb.ToString();
    }
}
