using Microsoft.EntityFrameworkCore;
using Ruth.Modules.Cms.Domain.Engine;
using Ruth.SharedKernel.Tenancy;

namespace Ruth.Modules.Cms.Infrastructure;

internal sealed class CmsTenantSeedContributor(CmsDbContext dbContext) : ITenantSeedContributor
{
    public int Order => 80;

    private static readonly (
        string Key,
        string Name,
        string Category,
        string Description,
        bool Interactive
    )[] _builtInBlockTypes =
    [
        (
            "cms.hero",
            "Hero Banner",
            "Design",
            "Full-width hero section with eyebrow, headline, subtitle, and primary/secondary call-to-action buttons.",
            false
        ),
        (
            "cms.feature-grid",
            "Feature & Mission Cards",
            "Design",
            "Responsive multi-column card grid highlighting programs, pillars, or services.",
            false
        ),
        (
            "cms.split-media",
            "Split Story & Media",
            "Design",
            "Two-column editorial story block pairing copy and a CTA with an image or visual spotlight.",
            false
        ),
        (
            "cms.stats-bar",
            "Impact Stats Strip",
            "Design",
            "High-contrast KPI strip showcasing measurable community outcomes and transparency metrics.",
            false
        ),
        (
            "cms.cta-banner",
            "Call-to-Action Banner",
            "Design",
            "Focused accent banner encouraging visitors to donate, volunteer, or register.",
            false
        ),
        (
            "cms.faq-accordion",
            "FAQ Accordion",
            "Design",
            "Accessible expandable frequently asked questions list powered by semantic disclosures.",
            false
        ),
        (
            "cms.accordion",
            "Dynamic Accordion",
            "Design",
            "Collapsible accordion section with dynamically added, removed, and reordered items.",
            false
        ),
        (
            "cms.contact-card",
            "Contact & Hours Card",
            "Design",
            "Organization contact details, hours, location, and quick action links.",
            false
        ),
        (
            "cms.html-content",
            "Rich HTML Content",
            "CMS",
            "Renders versioned, approved HTML & safe merge-token markup.",
            false
        ),
        (
            "cms.channel-feed",
            "Content Channel List",
            "CMS",
            "Lists published articles or stories from a CMS ContentChannel.",
            false
        ),
        (
            "cms.persisted-dataset",
            "Persisted Dataset View",
            "CMS",
            "Renders cached JSON output from a PersistedDataset.",
            false
        ),
        (
            "cms.adaptive-message",
            "Adaptive Message Banner",
            "Personalization",
            "Displays the highest-priority segment-targeted adaptation.",
            true
        ),
        (
            "cms.media-gallery",
            "Media Gallery",
            "Media",
            "Displays synced Vimeo/YouTube/HLS MediaElements.",
            true
        ),
        (
            "events.upcoming-events",
            "Upcoming Events & Registration",
            "Live Modules",
            "Displays published upcoming events from the Events module with direct registration links.",
            false
        ),
        (
            "finance.giving-campaigns",
            "Giving & Fundraising Campaigns",
            "Live Modules",
            "Displays active fundraising campaigns with goal progress and direct giving links.",
            false
        ),
        (
            "groups.group-finder",
            "Community Groups & Volunteer Finder",
            "Live Modules",
            "Interactive public group and volunteer team directory backed by the Groups module.",
            true
        ),
        (
            "commerce.storefront-showcase",
            "Storefront & Bookable Services",
            "Live Modules",
            "Displays active storefront products and bookable services from the Commerce module.",
            false
        ),
        (
            "lms.course-catalog",
            "Course Catalog & Learning",
            "Live Modules",
            "Lists public learning programs and courses from the LMS module.",
            false
        ),
        (
            "search.content-search",
            "Site & Content Search",
            "Search",
            "PostgreSQL full-text and trigram content search block for public portals.",
            true
        ),
    ];

    public async Task SeedTenantAsync(
        TenantId tenantId,
        CancellationToken cancellationToken = default
    )
    {
        await EnsureBuiltInBlockTypesAsync(dbContext, cancellationToken);
        await EnsureBuiltInThemesAsync(dbContext, cancellationToken);
    }

    internal static async Task EnsureBuiltInBlockTypesAsync(
        CmsDbContext dbContext,
        CancellationToken cancellationToken
    )
    {
        var existingKeys = await dbContext
            .BlockTypes.AsNoTracking()
            .Select(static b => b.Key)
            .ToListAsync(cancellationToken);
        var existingSet = new HashSet<string>(existingKeys, StringComparer.OrdinalIgnoreCase);

        var added = false;
        foreach (var (key, name, category, desc, interactive) in _builtInBlockTypes)
        {
            if (existingSet.Contains(key))
            {
                continue;
            }

            var res = CmsBlockType.Create(
                key,
                name,
                category,
                desc,
                requiresInteractivity: interactive,
                isSystem: true
            );
            if (res.IsSuccess)
            {
                _ = dbContext.BlockTypes.Add(res.Value);
                added = true;
            }
        }

        if (added)
        {
            _ = await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    internal static async Task EnsureBuiltInThemesAsync(
        CmsDbContext dbContext,
        CancellationToken cancellationToken
    )
    {
        var existingSlugs = await dbContext
            .Themes.AsNoTracking()
            .Select(static t => t.Slug)
            .ToListAsync(cancellationToken);
        var existingSet = new HashSet<string>(existingSlugs, StringComparer.OrdinalIgnoreCase);

        var added = false;
        foreach (var preset in CmsThemePresetCatalog.All)
        {
            if (existingSet.Contains(preset.Slug))
            {
                continue;
            }

            var res = CmsTheme.Create(
                preset.Name,
                preset.Slug,
                preset.Description,
                preset.CssCustomProperties,
                preset.CustomCss,
                isActive: true,
                isSystem: true
            );
            if (res.IsSuccess)
            {
                _ = dbContext.Themes.Add(res.Value);
                added = true;
            }
        }

        if (added)
        {
            _ = await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
