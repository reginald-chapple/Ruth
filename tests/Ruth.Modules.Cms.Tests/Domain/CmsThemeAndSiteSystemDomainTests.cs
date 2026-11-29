using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.Modules.Cms.Domain;
using Ruth.Modules.Cms.Domain.Engine;
using Xunit;

namespace Ruth.Modules.Cms.Tests.Domain;

public sealed class CmsThemeAndSiteSystemDomainTests
{
    [Fact]
    public void ThemePresetCatalog_ContainsFourCuratedPresetsWithLightAndDarkTokens()
    {
        Assert.Equal(4, CmsThemePresetCatalog.All.Count);

        foreach (var preset in CmsThemePresetCatalog.All)
        {
            Assert.NotNull(CmsThemePresetCatalog.FindByKey(preset.Key));
            Assert.True(preset.CssCustomProperties.ContainsKey("--cms-primary"));
            Assert.True(preset.CssCustomProperties.ContainsKey("--cms-bg"));
            Assert.True(preset.CssCustomProperties.ContainsKey("--cms-dark-bg"));
            Assert.True(preset.CssCustomProperties.ContainsKey("--cms-font-heading"));
            Assert.True(preset.CssCustomProperties.ContainsKey("--cms-header-style"));
        }
    }

    [Fact]
    public void CmsTheme_Update_EmitsLightAndDarkCssBundlesAndSanitizesClosingStyleTag()
    {
        var preset = CmsThemePresetCatalog.All[0];
        var theme = CmsTheme
            .Create(preset.Name, preset.Slug, preset.Description, preset.CssCustomProperties)
            .Value;

        var updatedTokens = new Dictionary<string, string>(
            preset.CssCustomProperties,
            StringComparer.Ordinal
        )
        {
            ["--cms-primary"] = "#0f766e",
            ["--cms-dark-bg"] = "#051917",
        };
        var updateRes = theme.Update(
            "Custom Teal",
            "Updated brand palette",
            updatedTokens,
            ".cms-hero { padding: 40px; }</style><script>alert(1)</script>",
            isActive: true
        );

        Assert.True(updateRes.IsSuccess);
        var css = theme.RenderCssBundle();
        Assert.Contains("--cms-primary: #0f766e;", css, StringComparison.Ordinal);
        Assert.Contains("[data-cms-mode=\"dark\"]", css, StringComparison.Ordinal);
        Assert.Contains("--cms-bg: #051917;", css, StringComparison.Ordinal);
        Assert.DoesNotContain("</style>", css, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SiteBrandingCodec_RoundTripsValidBrandingAndStripsUnsafeUrls()
    {
        var site = CmsSite.Create("Grace Community", "grace-community").Value;
        var branding = new CmsSiteBrandingDto(
            ServeAtRoot: true,
            Tagline: "Serving together",
            LogoUrl: "https://cdn.example.org/logo.png",
            FaviconUrl: "javascript:alert(1)",
            HeaderCtaLabel: "Donate",
            HeaderCtaHref: "/give",
            ShowThemeToggle: true,
            ShowMemberSignIn: false,
            DefaultColorMode: "dark",
            FooterAbout: "About our mission",
            FooterEmail: "hello@example.org",
            FooterPhone: "555-0100",
            FooterAddress: "123 Main St",
            FooterTaxNotice: "501(c)(3) tax-exempt",
            SeoDescription: "Grace Community portal",
            OgImageUrl: "https://cdn.example.org/og.png",
            CustomNavItems:
            [
                new CmsNavItemDto("Home", "/", Order: 0),
                new CmsNavItemDto("Bad", "javascript:evil()", Order: 1),
            ]
        );

        site.ApplyBranding(branding);
        var readBack = SiteBrandingCodec.Read(site.AttributeValues);

        Assert.True(readBack.ServeAtRoot);
        Assert.True(SiteBrandingCodec.IsServedAtRoot(site.AttributeValues));
        Assert.Equal("Serving together", readBack.Tagline);
        Assert.Equal("https://cdn.example.org/logo.png", readBack.LogoUrl);
        Assert.Null(readBack.FaviconUrl);
        Assert.Equal("Donate", readBack.HeaderCtaLabel);
        Assert.Equal("/give", readBack.HeaderCtaHref);
        Assert.False(readBack.ShowMemberSignIn);
        Assert.Equal("dark", readBack.DefaultColorMode);
        Assert.Equal("501(c)(3) tax-exempt", readBack.FooterTaxNotice);
        Assert.NotNull(readBack.CustomNavItems);
        var onlyNav = Assert.Single(readBack.CustomNavItems);
        Assert.Equal("/", onlyNav.Href);
    }

    [Fact]
    public void CmsPage_UpdateDetailsAndReplacePrimaryRoute_UpdatesRouteCleanly()
    {
        var siteId = CmsSiteId.Create();
        var layout1 = CmsLayoutId.Create();
        var layout2 = CmsLayoutId.Create();
        var page = CmsPage.Create(siteId, layout1, "About", "About Us").Value;
        _ = page.AddRoute("about-old");

        var updateRes = page.UpdateDetails(
            "Mission",
            "Our Mission",
            "Our Mission — Site",
            "Mission SEO",
            layout2,
            order: 2,
            PageNavDisplayMode.Always,
            isPublished: false
        );
        var routeRes = page.ReplacePrimaryRoute("/our-mission/");

        Assert.True(updateRes.IsSuccess);
        Assert.True(routeRes.IsSuccess);
        Assert.Equal(layout2, page.LayoutId);
        Assert.False(page.IsPublished);
        var onlyRoute = Assert.Single(page.Routes);
        Assert.Equal("our-mission", onlyRoute.Route);
    }
}
