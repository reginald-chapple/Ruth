using System.Text.Json;
using Ruth.Modules.Cms.Contracts.Engine;

namespace Ruth.Modules.Cms.Domain.Engine;

/// <summary>Pure deterministic codec storing structured site branding inside CmsSite.AttributeValues.</summary>
public static class SiteBrandingCodec
{
    public const string ServeAtRootKey = "site.serveAtRoot";
    private const string TaglineKey = "site.tagline";
    private const string LogoUrlKey = "site.logoUrl";
    private const string FaviconUrlKey = "site.faviconUrl";
    private const string HeaderCtaLabelKey = "site.headerCtaLabel";
    private const string HeaderCtaHrefKey = "site.headerCtaHref";
    private const string ShowThemeToggleKey = "site.showThemeToggle";
    private const string ShowMemberSignInKey = "site.showMemberSignIn";
    private const string DefaultColorModeKey = "site.defaultColorMode";
    private const string FooterAboutKey = "site.footerAbout";
    private const string FooterEmailKey = "site.footerEmail";
    private const string FooterPhoneKey = "site.footerPhone";
    private const string FooterAddressKey = "site.footerAddress";
    private const string FooterTaxNoticeKey = "site.footerTaxNotice";
    private const string SeoDescriptionKey = "site.seoDescription";
    private const string OgImageUrlKey = "site.ogImageUrl";
    private const string CustomNavItemsKey = "site.customNavItems";
    private const string FooterLinksKey = "site.footerLinks";
    private const string SocialLinksKey = "site.socialLinks";

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    public static CmsSiteBrandingDto Read(IReadOnlyDictionary<string, string?> attributes)
    {
        return new(
            ServeAtRoot: ParseBool(attributes, ServeAtRootKey, defaultValue: false),
            Tagline: GetTrimmed(attributes, TaglineKey),
            LogoUrl: SanitizeUrlOrNull(GetTrimmed(attributes, LogoUrlKey)),
            FaviconUrl: SanitizeUrlOrNull(GetTrimmed(attributes, FaviconUrlKey)),
            HeaderCtaLabel: GetTrimmed(attributes, HeaderCtaLabelKey),
            HeaderCtaHref: SanitizeUrlOrNull(GetTrimmed(attributes, HeaderCtaHrefKey)),
            ShowThemeToggle: ParseBool(attributes, ShowThemeToggleKey, defaultValue: true),
            ShowMemberSignIn: ParseBool(attributes, ShowMemberSignInKey, defaultValue: true),
            DefaultColorMode: NormalizeColorMode(GetTrimmed(attributes, DefaultColorModeKey)),
            FooterAbout: GetTrimmed(attributes, FooterAboutKey),
            FooterEmail: GetTrimmed(attributes, FooterEmailKey),
            FooterPhone: GetTrimmed(attributes, FooterPhoneKey),
            FooterAddress: GetTrimmed(attributes, FooterAddressKey),
            FooterTaxNotice: GetTrimmed(attributes, FooterTaxNoticeKey),
            SeoDescription: GetTrimmed(attributes, SeoDescriptionKey),
            OgImageUrl: SanitizeUrlOrNull(GetTrimmed(attributes, OgImageUrlKey)),
            CustomNavItems: ReadNavList(attributes, CustomNavItemsKey),
            FooterLinks: ReadNavList(attributes, FooterLinksKey),
            SocialLinks: ReadNavList(attributes, SocialLinksKey)
        );
    }

    public static void Write(CmsSite site, CmsSiteBrandingDto branding)
    {
        site.SetAttributeValue(ServeAtRootKey, branding.ServeAtRoot ? "true" : "false");
        SetOptional(site, TaglineKey, branding.Tagline);
        SetOptional(site, LogoUrlKey, SanitizeUrlOrNull(branding.LogoUrl));
        SetOptional(site, FaviconUrlKey, SanitizeUrlOrNull(branding.FaviconUrl));
        SetOptional(site, HeaderCtaLabelKey, branding.HeaderCtaLabel);
        SetOptional(site, HeaderCtaHrefKey, SanitizeUrlOrNull(branding.HeaderCtaHref));
        site.SetAttributeValue(ShowThemeToggleKey, branding.ShowThemeToggle ? "true" : "false");
        site.SetAttributeValue(ShowMemberSignInKey, branding.ShowMemberSignIn ? "true" : "false");
        site.SetAttributeValue(DefaultColorModeKey, NormalizeColorMode(branding.DefaultColorMode));
        SetOptional(site, FooterAboutKey, branding.FooterAbout);
        SetOptional(site, FooterEmailKey, branding.FooterEmail);
        SetOptional(site, FooterPhoneKey, branding.FooterPhone);
        SetOptional(site, FooterAddressKey, branding.FooterAddress);
        SetOptional(site, FooterTaxNoticeKey, branding.FooterTaxNotice);
        SetOptional(site, SeoDescriptionKey, branding.SeoDescription);
        SetOptional(site, OgImageUrlKey, SanitizeUrlOrNull(branding.OgImageUrl));
        WriteNavList(site, CustomNavItemsKey, branding.CustomNavItems);
        WriteNavList(site, FooterLinksKey, branding.FooterLinks);
        WriteNavList(site, SocialLinksKey, branding.SocialLinks);
    }

    public static bool IsServedAtRoot(IReadOnlyDictionary<string, string?> attributes)
    {
        return ParseBool(attributes, ServeAtRootKey, defaultValue: false);
    }

    private static void SetOptional(CmsSite site, string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            site.RemoveAttributeValue(key);
        }
        else
        {
            site.SetAttributeValue(key, value.Trim());
        }
    }

    private static string? GetTrimmed(IReadOnlyDictionary<string, string?> attributes, string key)
    {
        return attributes.TryGetValue(key, out var raw) && !string.IsNullOrWhiteSpace(raw)
            ? raw.Trim()
            : null;
    }

    private static bool ParseBool(
        IReadOnlyDictionary<string, string?> attributes,
        string key,
        bool defaultValue
    )
    {
        return attributes.TryGetValue(key, out var raw) && bool.TryParse(raw, out var parsed)
            ? parsed
            : defaultValue;
    }

    private static string NormalizeColorMode(string? mode)
    {
        return string.Equals(mode, "dark", StringComparison.OrdinalIgnoreCase) ? "dark"
            : string.Equals(mode, "system", StringComparison.OrdinalIgnoreCase) ? "system"
            : "light";
    }

    private static string? SanitizeUrlOrNull(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var trimmed = raw.Trim();
        return CmsTextNormalizer.IsSafeHttpOrRelativeUrl(trimmed) ? trimmed : null;
    }

    private static List<CmsNavItemDto> ReadNavList(
        IReadOnlyDictionary<string, string?> attributes,
        string key
    )
    {
        var raw = GetTrimmed(attributes, key);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        try
        {
            var items = JsonSerializer.Deserialize<List<CmsNavItemDto>>(raw, _jsonOptions);
            return items is null ? [] : SanitizeNavItems(items);
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static void WriteNavList(CmsSite site, string key, IReadOnlyList<CmsNavItemDto>? items)
    {
        var sanitized = items is null ? [] : SanitizeNavItems(items);
        if (sanitized.Count == 0)
        {
            site.RemoveAttributeValue(key);
            return;
        }

        site.SetAttributeValue(key, JsonSerializer.Serialize(sanitized, _jsonOptions));
    }

    private static List<CmsNavItemDto> SanitizeNavItems(IEnumerable<CmsNavItemDto> rawItems)
    {
        List<CmsNavItemDto> clean = [];
        var idx = 0;
        foreach (var item in rawItems)
        {
            if (string.IsNullOrWhiteSpace(item.Label))
            {
                continue;
            }

            var href = SanitizeUrlOrNull(item.Href);
            if (href is null)
            {
                continue;
            }

            clean.Add(
                new CmsNavItemDto(
                    item.Label.Trim(),
                    href,
                    item.IsExternal || href.StartsWith("http", StringComparison.OrdinalIgnoreCase),
                    item.PageId,
                    item.Order == 0 ? idx : item.Order
                )
            );
            idx++;
        }

        return clean;
    }
}
