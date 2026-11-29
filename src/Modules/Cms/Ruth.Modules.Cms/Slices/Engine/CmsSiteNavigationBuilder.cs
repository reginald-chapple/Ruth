using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.Modules.Cms.Domain.Engine;

namespace Ruth.Modules.Cms.Slices.Engine;

internal static class CmsSiteNavigationBuilder
{
    public static List<CmsNavItemDto> Build(List<CmsPage> sitePages, CmsSiteBrandingDto branding)
    {
        if (branding.CustomNavItems is { Count: > 0 } customNav)
        {
            return [.. customNav.OrderBy(static item => item.Order)];
        }

        List<CmsNavItemDto> items = [];
        foreach (var page in sitePages)
        {
            if (
                !page.IsPublished
                || page.DisplayInNavWhen == PageNavDisplayMode.Never
                || page.ParentPageId is not null
            )
            {
                continue;
            }

            var primaryRoute = page.Routes.FirstOrDefault()?.Route ?? string.Empty;
            if (primaryRoute.Contains('{', StringComparison.Ordinal))
            {
                continue;
            }

            var href = string.IsNullOrEmpty(primaryRoute) ? "/" : $"/{primaryRoute}";
            items.Add(
                new CmsNavItemDto(
                    page.InternalName,
                    href,
                    IsExternal: false,
                    PageId: page.Id.Value,
                    Order: page.Order
                )
            );
        }

        return items;
    }

    public static ResolvedCmsPageResponse BuildResolvedResponse(
        CmsSite site,
        CmsLayout layout,
        CmsPage matchedPage,
        CmsTheme? theme,
        List<CmsPage> sitePages,
        string matchedRoute,
        IReadOnlyDictionary<string, string> routeParams,
        IReadOnlyDictionary<string, string>? queryParams,
        IReadOnlyDictionary<string, IReadOnlyList<CmsBlockResponse>> blocksByZone,
        IReadOnlyDictionary<Guid, HtmlContentResponse> activeHtml
    )
    {
        var resolvedContexts = CmsRouteMatcher.ExtractPageContexts(
            matchedPage.Contexts,
            routeParams,
            queryParams
        );
        var branding = SiteBrandingCodec.Read(site.AttributeValues);
        var navItems = Build(sitePages, branding);

        return new(
            CmsProjectionMapper.ToResponse(site),
            CmsProjectionMapper.ToResponse(layout),
            CmsProjectionMapper.ToResponse(matchedPage),
            theme is null ? null : CmsProjectionMapper.ToResponse(theme),
            matchedRoute,
            routeParams,
            resolvedContexts,
            blocksByZone,
            activeHtml,
            navItems,
            branding
        );
    }
}
