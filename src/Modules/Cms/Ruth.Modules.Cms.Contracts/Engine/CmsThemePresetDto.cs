namespace Ruth.Modules.Cms.Contracts.Engine;

/// <summary>Describes a curated built-in CMS theme preset with palette, typography, and layout tokens.</summary>
public sealed record CmsThemePresetDto(
    string Key,
    string Name,
    string Slug,
    string Description,
    string Category,
    string HeaderStyle,
    string FooterStyle,
    IReadOnlyDictionary<string, string> CssCustomProperties,
    string? CustomCss = null
);
