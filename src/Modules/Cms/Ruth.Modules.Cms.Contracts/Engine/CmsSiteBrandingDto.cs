namespace Ruth.Modules.Cms.Contracts.Engine;

/// <summary>Structured brand identity, header/footer chrome, navigation, and SEO configuration for a CMS site.</summary>
public sealed record CmsSiteBrandingDto(
    bool ServeAtRoot = false,
    string? Tagline = null,
    string? LogoUrl = null,
    string? FaviconUrl = null,
    string? HeaderCtaLabel = null,
    string? HeaderCtaHref = null,
    bool ShowThemeToggle = true,
    bool ShowMemberSignIn = true,
    string DefaultColorMode = "light",
    string? FooterAbout = null,
    string? FooterEmail = null,
    string? FooterPhone = null,
    string? FooterAddress = null,
    string? FooterTaxNotice = null,
    string? SeoDescription = null,
    string? OgImageUrl = null,
    IReadOnlyList<CmsNavItemDto>? CustomNavItems = null,
    IReadOnlyList<CmsNavItemDto>? FooterLinks = null,
    IReadOnlyList<CmsNavItemDto>? SocialLinks = null
)
{
    /// <summary>Default empty branding configuration.</summary>
    public static CmsSiteBrandingDto Empty { get; } = new();
}
