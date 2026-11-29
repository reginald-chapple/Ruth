using Ruth.SharedKernel.Messaging;

namespace Ruth.Modules.Cms.Contracts.Engine;

/// <summary>Provisions a complete multi-page public starter website with layouts, theme preset, navigation, and live blocks.</summary>
public sealed record ProvisionStarterSiteCommand(
    string SiteName,
    string Slug,
    string? ThemePresetKey = "civic-modern",
    Guid? ThemeId = null,
    string? PrimaryDomain = null,
    string? Tagline = null,
    string? FooterTaxNotice = null,
    bool ServeAtRoot = true
) : ICommand<CmsSiteResponse>;
