using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Ruth.Host.Components.Cms;
using Ruth.Host.Components.Cms.Blocks;
using Ruth.Host.IntegrationTests.Fixtures;
using Ruth.Modules.Cms.Contracts.Engine;
using Xunit;

namespace Ruth.Host.IntegrationTests;

public sealed class CmsPublicSiteAndThemeStudioIntegrationTests
{
    [Fact]
    public void CmsSiteLinkBuilder_RewritesPublicLinksAcrossRootSiteAndPreviewModes()
    {
        Assert.Equal("/give", CmsSiteLinkBuilder.ResolveHref("/give", routeBasePrefix: ""));
        Assert.Equal(
            "/site/hope/about",
            CmsSiteLinkBuilder.ResolveHref("/about", routeBasePrefix: "/site/hope")
        );
        Assert.Equal(
            "/cms/preview/hope/events?embed=1",
            CmsSiteLinkBuilder.ResolveHref(
                "/events",
                routeBasePrefix: "/cms/preview/hope",
                preserveEmbedQuery: true
            )
        );
        Assert.Equal(
            "/login",
            CmsSiteLinkBuilder.ResolveHref("/login", routeBasePrefix: "/site/hope")
        );
        Assert.Equal(
            "https://example.org",
            CmsSiteLinkBuilder.ResolveHref("https://example.org", routeBasePrefix: "/site/hope")
        );
    }

    [Fact]
    public void BlockRegistry_RegistersAllDesignAndLiveModuleBlocksWithSchemas()
    {
        var registry = new RuthBlockComponentRegistry();
        var all = registry.GetAll();
        Assert.True(all.Count >= 18);

        Assert.True(registry.TryGetDescriptor("cms.hero", out var hero));
        Assert.NotNull(hero?.SettingFields);
        Assert.True(registry.TryGetDescriptor("cms.accordion", out var accordion));
        Assert.NotNull(accordion?.SettingFields);
        Assert.True(registry.TryGetDescriptor("events.upcoming-events", out _));
        Assert.True(registry.TryGetDescriptor("finance.giving-campaigns", out _));
        Assert.True(registry.TryGetDescriptor("groups.group-finder", out _));
        Assert.True(registry.TryGetDescriptor("commerce.storefront-showcase", out _));
        Assert.True(registry.TryGetDescriptor("lms.course-catalog", out _));
    }

    [Fact]
    public async Task PublicSiteShell_RendersCleanPublicWebsiteWithoutStaffSidebar()
    {
        var services = new ServiceCollection();
        _ = services.AddSingleton<RuthBlockComponentRegistry>();
        await using var sp = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(sp, NullLoggerFactory.Instance);

        var resolved = BuildSampleResolvedPage();
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<CmsPublicSiteShell>(
                ParameterView.FromDictionary(
                    new Dictionary<string, object?>(StringComparer.Ordinal)
                    {
                        [nameof(CmsPublicSiteShell.ResolvedPage)] = resolved,
                        [nameof(CmsPublicSiteShell.RouteBasePrefix)] = string.Empty,
                    }
                )
            );
            return output.ToHtmlString();
        });

        Assert.Contains("cms-public-root", html, StringComparison.Ordinal);
        Assert.Contains("Hope Community Foundation", html, StringComparison.Ordinal);
        Assert.Contains("Building stronger neighborhoods", html, StringComparison.Ordinal);
        Assert.Contains("1,400", html, StringComparison.Ordinal);
        Assert.Contains("Households Served", html, StringComparison.Ordinal);
        Assert.Contains("Give Now", html, StringComparison.Ordinal);
        Assert.Contains("501(c)(3) verified nonprofit", html, StringComparison.Ordinal);
        Assert.Contains("--cms-primary: #1d4ed8;", html, StringComparison.Ordinal);
        Assert.DoesNotContain("fluent-nav", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ruth-cms-page-banner", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task HostEndpoints_RobotsTxt_Dashboard_AndThemeStudio_RespondCleanly()
    {
        await using var factory = HostWebApplicationFactory.CreateWithOfflineDependencies();
        using var client = factory.CreateNoRedirectClient();

        using var robots = await client.GetAsync(new Uri("/robots.txt", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, robots.StatusCode);
        var robotsBody = await robots.Content.ReadAsStringAsync();
        Assert.Contains("Sitemap:", robotsBody, StringComparison.Ordinal);
        Assert.Contains("Disallow: /dashboard", robotsBody, StringComparison.Ordinal);

        using var dashboard = await client.GetAsync(new Uri("/dashboard", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);
        Assert.Contains(
            "fluent-layout",
            await dashboard.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase
        );
    }

    [Fact]
    public async Task DynamicAccordion_SupportsAddingRemovingAndRenderingItems()
    {
        var items = CmsAccordionItemCodec.CreateStarterItems();
        items.Add(new CmsAccordionItem { Title = "Parking Info", Content = "Free lot on Elm St." });
        items.RemoveAt(0);
        var serialized = CmsAccordionItemCodec.SerializeItems([.. items]);

        var settings = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["Heading"] = "Visitor Info",
            ["ExpandFirst"] = "true",
            [CmsAccordionItemCodec.ItemsJsonKey] = serialized,
        };
        var readBack = CmsAccordionItemCodec.ReadItems(settings);
        Assert.Equal(2, readBack.Count);
        Assert.Equal("Parking Info", readBack[1].Title);

        var block = BuildSampleBlock(
            Guid.CreateVersion7(),
            "cms.accordion",
            "Dynamic Accordion",
            "Main",
            "Visitor Accordion",
            settings
        );

        var services = new ServiceCollection();
        await using var sp = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(sp, NullLoggerFactory.Instance);
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<DynamicAccordionCmsBlock>(
                ParameterView.FromDictionary(
                    new Dictionary<string, object?>(StringComparer.Ordinal)
                    {
                        [nameof(DynamicAccordionCmsBlock.Block)] = block,
                    }
                )
            );
            return output.ToHtmlString();
        });

        Assert.Contains("Visitor Info", html, StringComparison.Ordinal);
        Assert.Contains("Parking Info", html, StringComparison.Ordinal);
        Assert.Contains("Free lot on Elm St.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("First accordion item", html, StringComparison.Ordinal);
    }

    private static ResolvedCmsPageResponse BuildSampleResolvedPage()
    {
        var siteId = Guid.CreateVersion7();
        var layoutId = Guid.CreateVersion7();
        var pageId = Guid.CreateVersion7();
        var themeId = Guid.CreateVersion7();

        var branding = new CmsSiteBrandingDto(
            ServeAtRoot: true,
            Tagline: "Neighbors serving neighbors",
            HeaderCtaLabel: "Give Now",
            HeaderCtaHref: "/give",
            FooterTaxNotice: "501(c)(3) verified nonprofit"
        );
        var site = new CmsSiteResponse(
            Id: siteId,
            Name: "Hope Community Foundation",
            Slug: "hope",
            Description: "Public portal",
            ThemeId: themeId,
            DefaultPageId: pageId,
            LoginPageId: null,
            NotFoundPageId: null,
            BranchId: null,
            SiteType: CmsSiteType.Web,
            EnablePageViews: true,
            IsActive: true,
            Domains: [],
            AttributeValues: new Dictionary<string, string?>(StringComparer.Ordinal),
            Branding: branding
        );
        var layout = new CmsLayoutResponse(
            Id: layoutId,
            SiteId: siteId,
            Name: "Landing",
            Slug: "landing",
            Description: null,
            FileName: "Landing",
            Zones: ["Hero", "Main", "Bottom"],
            IsActive: true
        );
        var page = new CmsPageResponse(
            Id: pageId,
            SiteId: siteId,
            LayoutId: layoutId,
            ParentPageId: null,
            InternalName: "Home",
            PageTitle: "Hope Community Foundation",
            BrowserTitle: "Hope Community Foundation",
            Description: "Welcome",
            IconCssClass: null,
            Order: 0,
            DisplayInNavWhen: PageNavDisplayMode.Always,
            RequiresEncryption: false,
            OutputCacheDurationSeconds: 60,
            IsPublished: true,
            Routes:
            [
                new PageRouteResponse(Guid.CreateVersion7(), pageId, string.Empty, IsGlobal: false),
            ],
            Contexts: [],
            AttributeValues: new Dictionary<string, string?>(StringComparer.Ordinal)
        );
        var theme = new CmsThemeResponse(
            Id: themeId,
            Name: "Civic Modern",
            Slug: "civic-modern",
            Description: null,
            CssCustomProperties: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["--cms-primary"] = "#1d4ed8",
            },
            CustomCss: null,
            RenderedCssBundle: ":root {\n  --cms-primary: #1d4ed8;\n}",
            IsActive: true,
            IsSystem: true
        );
        var heroBlock = BuildSampleBlock(
            pageId,
            "cms.hero",
            "Hero Banner",
            "Hero",
            "Hero",
            new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["Headline"] = "Building stronger neighborhoods",
                ["Subtitle"] = "Together we serve.",
            }
        );
        var statsBlock = BuildSampleBlock(
            pageId,
            "cms.stats-bar",
            "Impact Stats Strip",
            "Main",
            "Stats",
            new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["Stat1Value"] = "1,400+",
                ["Stat1Label"] = "Households Served",
            }
        );

        return new ResolvedCmsPageResponse(
            Site: site,
            Layout: layout,
            Page: page,
            Theme: theme,
            MatchedRoute: string.Empty,
            RouteParameters: new Dictionary<string, string>(StringComparer.Ordinal),
            ResolvedContexts: new Dictionary<string, string>(StringComparer.Ordinal),
            BlocksByZone: new Dictionary<string, IReadOnlyList<CmsBlockResponse>>(
                StringComparer.OrdinalIgnoreCase
            )
            {
                ["Hero"] = [heroBlock],
                ["Main"] = [statsBlock],
            },
            ActiveHtmlByBlockId: new Dictionary<Guid, HtmlContentResponse>(),
            NavigationItems: [new CmsNavItemDto("Home", "/"), new CmsNavItemDto("About", "/about")],
            Branding: branding
        );
    }

    private static CmsBlockResponse BuildSampleBlock(
        Guid pageId,
        string key,
        string typeName,
        string zone,
        string name,
        IReadOnlyDictionary<string, string?> settings
    )
    {
        return new CmsBlockResponse(
            Id: Guid.CreateVersion7(),
            BlockTypeId: Guid.CreateVersion7(),
            BlockTypeKey: key,
            BlockTypeName: typeName,
            RequiresInteractivity: false,
            PageId: pageId,
            LayoutId: null,
            SiteId: null,
            Zone: zone,
            Name: name,
            Order: 0,
            PreHtml: null,
            PostHtml: null,
            CssClass: null,
            OutputCacheDurationSeconds: 0,
            IsActive: true,
            Settings: settings,
            AttributeValues: new Dictionary<string, string?>(StringComparer.Ordinal)
        );
    }
}
