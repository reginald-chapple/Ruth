using Ruth.Modules.Cms.Contracts.Engine;

namespace Ruth.Modules.Cms.Domain.Engine;

/// <summary>Curated catalog of built-in production CMS theme presets with full light/dark design tokens.</summary>
public static class CmsThemePresetCatalog
{
    public const string CivicModernKey = "civic-modern";
    public const string EditorialStoryKey = "editorial-story";
    public const string CommunityWarmKey = "community-warm";
    public const string MinimalContrastKey = "minimal-contrast";

    public static IReadOnlyList<CmsThemePresetDto> All { get; } =
    [BuildCivicModern(), BuildEditorialStory(), BuildCommunityWarm(), BuildMinimalContrast()];

    public static CmsThemePresetDto? FindByKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        var normalized = CmsTextNormalizer.NormalizeSlug(key);
        return All.FirstOrDefault(p =>
            string.Equals(p.Key, normalized, StringComparison.OrdinalIgnoreCase)
            || string.Equals(p.Slug, normalized, StringComparison.OrdinalIgnoreCase)
        );
    }

    private static CmsThemePresetDto BuildCivicModern()
    {
        return new(
            Key: CivicModernKey,
            Name: "Civic Modern",
            Slug: CivicModernKey,
            Description: "Crisp royal cobalt and cool slate surfaces with clean geometric typography and a translucent sticky header.",
            Category: "Nonprofit & Civic",
            HeaderStyle: "glass",
            FooterStyle: "columns",
            CssCustomProperties: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["--cms-preset-key"] = CivicModernKey,
                ["--cms-header-style"] = "glass",
                ["--cms-footer-style"] = "columns",
                ["--cms-button-style"] = "rounded",
                ["--cms-bg"] = "#f8fafc",
                ["--cms-surface"] = "#ffffff",
                ["--cms-surface-alt"] = "#f1f5f9",
                ["--cms-ink"] = "#0f172a",
                ["--cms-muted"] = "#475569",
                ["--cms-border"] = "#e2e8f0",
                ["--cms-primary"] = "#1d4ed8",
                ["--cms-primary-hover"] = "#1e40af",
                ["--cms-primary-ink"] = "#ffffff",
                ["--cms-accent"] = "#0ea5e9",
                ["--cms-accent-soft"] = "#e0f2fe",
                ["--cms-hero-bg"] =
                    "linear-gradient(135deg, #0f172a 0%, #1e3a8a 55%, #1d4ed8 100%)",
                ["--cms-hero-ink"] = "#ffffff",
                ["--cms-dark-bg"] = "#0b1120",
                ["--cms-dark-surface"] = "#111827",
                ["--cms-dark-surface-alt"] = "#1e293b",
                ["--cms-dark-ink"] = "#f8fafc",
                ["--cms-dark-muted"] = "#94a3b8",
                ["--cms-dark-border"] = "#1f2937",
                ["--cms-font-heading"] = "'Segoe UI', system-ui, -apple-system, sans-serif",
                ["--cms-font-body"] = "'Segoe UI', system-ui, -apple-system, sans-serif",
                ["--cms-radius"] = "12px",
                ["--cms-radius-lg"] = "20px",
                ["--cms-max-width"] = "1200px",
                ["--cms-section-gap"] = "64px",
            }
        );
    }

    private static CmsThemePresetDto BuildEditorialStory()
    {
        return new(
            Key: EditorialStoryKey,
            Name: "Editorial Story",
            Slug: EditorialStoryKey,
            Description: "Warm alabaster paper, deep forest emerald, and refined serif headlines built for foundations and storytelling.",
            Category: "Foundation & Editorial",
            HeaderStyle: "solid",
            FooterStyle: "columns",
            CssCustomProperties: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["--cms-preset-key"] = EditorialStoryKey,
                ["--cms-header-style"] = "solid",
                ["--cms-footer-style"] = "columns",
                ["--cms-button-style"] = "square",
                ["--cms-bg"] = "#faf8f4",
                ["--cms-surface"] = "#ffffff",
                ["--cms-surface-alt"] = "#f2eee6",
                ["--cms-ink"] = "#1c1917",
                ["--cms-muted"] = "#57534e",
                ["--cms-border"] = "#e7e0d4",
                ["--cms-primary"] = "#14532d",
                ["--cms-primary-hover"] = "#166534",
                ["--cms-primary-ink"] = "#ffffff",
                ["--cms-accent"] = "#b45309",
                ["--cms-accent-soft"] = "#fef3c7",
                ["--cms-hero-bg"] =
                    "linear-gradient(135deg, #14281d 0%, #14532d 60%, #1f6f43 100%)",
                ["--cms-hero-ink"] = "#fafaf9",
                ["--cms-dark-bg"] = "#12110f",
                ["--cms-dark-surface"] = "#1c1917",
                ["--cms-dark-surface-alt"] = "#292524",
                ["--cms-dark-ink"] = "#f5f5f4",
                ["--cms-dark-muted"] = "#a8a29e",
                ["--cms-dark-border"] = "#312e2b",
                ["--cms-font-heading"] = "Georgia, 'Iowan Old Style', 'Times New Roman', serif",
                ["--cms-font-body"] = "system-ui, -apple-system, 'Segoe UI', sans-serif",
                ["--cms-radius"] = "6px",
                ["--cms-radius-lg"] = "12px",
                ["--cms-max-width"] = "1140px",
                ["--cms-section-gap"] = "72px",
            }
        );
    }

    private static CmsThemePresetDto BuildCommunityWarm()
    {
        return new(
            Key: CommunityWarmKey,
            Name: "Community Warm",
            Slug: CommunityWarmKey,
            Description: "Sunlit cream canvas with vibrant terracotta coral accents and approachable pill controls for local community hubs.",
            Category: "Community & Outreach",
            HeaderStyle: "centered",
            FooterStyle: "centered",
            CssCustomProperties: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["--cms-preset-key"] = CommunityWarmKey,
                ["--cms-header-style"] = "centered",
                ["--cms-footer-style"] = "centered",
                ["--cms-button-style"] = "pill",
                ["--cms-bg"] = "#fffbf7",
                ["--cms-surface"] = "#ffffff",
                ["--cms-surface-alt"] = "#fef3ea",
                ["--cms-ink"] = "#271a14",
                ["--cms-muted"] = "#6b554b",
                ["--cms-border"] = "#f3dfd1",
                ["--cms-primary"] = "#c2410c",
                ["--cms-primary-hover"] = "#9a3412",
                ["--cms-primary-ink"] = "#ffffff",
                ["--cms-accent"] = "#0f766e",
                ["--cms-accent-soft"] = "#ccfbf1",
                ["--cms-hero-bg"] =
                    "linear-gradient(135deg, #431407 0%, #9a3412 50%, #ea580c 100%)",
                ["--cms-hero-ink"] = "#fff7ed",
                ["--cms-dark-bg"] = "#17110e",
                ["--cms-dark-surface"] = "#221915",
                ["--cms-dark-surface-alt"] = "#2f231d",
                ["--cms-dark-ink"] = "#fef6f0",
                ["--cms-dark-muted"] = "#c4aba0",
                ["--cms-dark-border"] = "#3b2c25",
                ["--cms-font-heading"] = "'Avenir Next', 'Segoe UI', system-ui, sans-serif",
                ["--cms-font-body"] = "'Segoe UI', system-ui, -apple-system, sans-serif",
                ["--cms-radius"] = "16px",
                ["--cms-radius-lg"] = "24px",
                ["--cms-max-width"] = "1180px",
                ["--cms-section-gap"] = "60px",
            }
        );
    }

    private static CmsThemePresetDto BuildMinimalContrast()
    {
        return new(
            Key: MinimalContrastKey,
            Name: "Minimal High-Contrast",
            Slug: MinimalContrastKey,
            Description: "Architectural monochrome precision with electric indigo focus accents and WCAG AAA legibility.",
            Category: "Minimal & Accessible",
            HeaderStyle: "minimal",
            FooterStyle: "compact",
            CssCustomProperties: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["--cms-preset-key"] = MinimalContrastKey,
                ["--cms-header-style"] = "minimal",
                ["--cms-footer-style"] = "compact",
                ["--cms-button-style"] = "square",
                ["--cms-bg"] = "#ffffff",
                ["--cms-surface"] = "#ffffff",
                ["--cms-surface-alt"] = "#f4f4f5",
                ["--cms-ink"] = "#09090b",
                ["--cms-muted"] = "#3f3f46",
                ["--cms-border"] = "#d4d4d8",
                ["--cms-primary"] = "#18181b",
                ["--cms-primary-hover"] = "#27272a",
                ["--cms-primary-ink"] = "#ffffff",
                ["--cms-accent"] = "#4f46e5",
                ["--cms-accent-soft"] = "#eef2ff",
                ["--cms-hero-bg"] =
                    "linear-gradient(135deg, #09090b 0%, #18181b 60%, #312e81 100%)",
                ["--cms-hero-ink"] = "#ffffff",
                ["--cms-dark-bg"] = "#09090b",
                ["--cms-dark-surface"] = "#18181b",
                ["--cms-dark-surface-alt"] = "#27272a",
                ["--cms-dark-ink"] = "#ffffff",
                ["--cms-dark-muted"] = "#a1a1aa",
                ["--cms-dark-border"] = "#3f3f46",
                ["--cms-font-heading"] = "system-ui, -apple-system, 'Helvetica Neue', sans-serif",
                ["--cms-font-body"] = "system-ui, -apple-system, 'Helvetica Neue', sans-serif",
                ["--cms-radius"] = "4px",
                ["--cms-radius-lg"] = "8px",
                ["--cms-max-width"] = "1120px",
                ["--cms-section-gap"] = "56px",
            }
        );
    }
}
