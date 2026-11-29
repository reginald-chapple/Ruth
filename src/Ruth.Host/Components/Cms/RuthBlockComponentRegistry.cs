using Ruth.Host.Components.Cms.Blocks;

namespace Ruth.Host.Components.Cms;

/// <summary>Compile-time registry mapping CMS block keys to Blazor DynamicComponent types implementing IRuthBlock.</summary>
public sealed class RuthBlockComponentRegistry
{
    private readonly Dictionary<string, RuthBlockDescriptor> _descriptors = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["cms.hero"] = new(
            "cms.hero",
            "Hero Banner",
            "Design",
            RequiresInteractivity: false,
            typeof(HeroBannerCmsBlock),
            SupportsSiteContext: true,
            DefaultZone: "Hero",
            Description: "Full-width hero banner with eyebrow, headline, subtitle, and dual CTA buttons.",
            SettingFields: CmsBlockSchemaCatalog.HeroFields
        ),
        ["cms.feature-grid"] = new(
            "cms.feature-grid",
            "Feature & Mission Cards",
            "Design",
            RequiresInteractivity: false,
            typeof(FeatureGridCmsBlock),
            SupportsSiteContext: true,
            DefaultZone: "Main",
            Description: "Multi-column card grid highlighting programs, pillars, or services.",
            SettingFields: CmsBlockSchemaCatalog.FeatureGridFields
        ),
        ["cms.split-media"] = new(
            "cms.split-media",
            "Split Story & Media",
            "Design",
            RequiresInteractivity: false,
            typeof(SplitMediaCmsBlock),
            SupportsSiteContext: true,
            DefaultZone: "Main",
            Description: "Two-column narrative story paired with an image or visual spotlight.",
            SettingFields: CmsBlockSchemaCatalog.SplitMediaFields
        ),
        ["cms.stats-bar"] = new(
            "cms.stats-bar",
            "Impact Stats Strip",
            "Design",
            RequiresInteractivity: false,
            typeof(ImpactStatsCmsBlock),
            SupportsSiteContext: false,
            DefaultZone: "Main",
            Description: "High-contrast KPI strip showcasing measurable community outcomes.",
            SettingFields: CmsBlockSchemaCatalog.StatsBarFields
        ),
        ["cms.cta-banner"] = new(
            "cms.cta-banner",
            "Call-to-Action Banner",
            "Design",
            RequiresInteractivity: false,
            typeof(CtaBannerCmsBlock),
            SupportsSiteContext: true,
            DefaultZone: "Bottom",
            Description: "Focused accent banner prompting visitors to give or get involved.",
            SettingFields: CmsBlockSchemaCatalog.CtaBannerFields
        ),
        ["cms.faq-accordion"] = new(
            "cms.faq-accordion",
            "FAQ Accordion",
            "Design",
            RequiresInteractivity: false,
            typeof(FaqAccordionCmsBlock),
            SupportsSiteContext: false,
            DefaultZone: "Bottom",
            Description: "Expandable accessible FAQ list with dynamic items.",
            SettingFields: CmsBlockSchemaCatalog.FaqFields
        ),
        ["cms.accordion"] = new(
            "cms.accordion",
            "Dynamic Accordion",
            "Design",
            RequiresInteractivity: false,
            typeof(DynamicAccordionCmsBlock),
            SupportsSiteContext: false,
            DefaultZone: "Main",
            Description: "Collapsible accordion where you can dynamically add, reorder, and remove items.",
            SettingFields: CmsBlockSchemaCatalog.DynamicAccordionFields
        ),
        ["cms.contact-card"] = new(
            "cms.contact-card",
            "Contact & Hours Card",
            "Design",
            RequiresInteractivity: false,
            typeof(ContactCardCmsBlock),
            SupportsSiteContext: true,
            DefaultZone: "Sidebar",
            Description: "Organization contact information, office hours, and action CTA.",
            SettingFields: CmsBlockSchemaCatalog.ContactCardFields
        ),
        ["cms.html-content"] = new(
            "cms.html-content",
            "Rich HTML Content",
            "CMS",
            RequiresInteractivity: false,
            typeof(HtmlContentCmsBlock),
            SupportsSiteContext: false,
            DefaultZone: "Main",
            Description: "Versioned, approved HTML & safe merge-token content."
        ),
        ["cms.channel-feed"] = new(
            "cms.channel-feed",
            "Content Channel List",
            "CMS",
            RequiresInteractivity: false,
            typeof(ContentChannelListCmsBlock),
            SupportsSiteContext: false,
            DefaultZone: "Main",
            Description: "Lists published stories/articles from a CMS ContentChannel.",
            SettingFields: CmsBlockSchemaCatalog.ChannelFeedFields
        ),
        ["cms.persisted-dataset"] = new(
            "cms.persisted-dataset",
            "Persisted Dataset View",
            "CMS",
            RequiresInteractivity: false,
            typeof(PersistedDatasetCmsBlock),
            SupportsSiteContext: false,
            DefaultZone: "Main",
            Description: "Displays cached JSON output from a PersistedDataset."
        ),
        ["cms.adaptive-message"] = new(
            "cms.adaptive-message",
            "Adaptive Message Banner",
            "Personalization",
            RequiresInteractivity: true,
            typeof(AdaptiveMessageCmsBlock),
            SupportsSiteContext: false,
            DefaultZone: "Main",
            Description: "Displays the highest-priority segment-targeted adaptation."
        ),
        ["cms.media-gallery"] = new(
            "cms.media-gallery",
            "Media Gallery",
            "Media",
            RequiresInteractivity: true,
            typeof(MediaGalleryCmsBlock),
            SupportsSiteContext: false,
            DefaultZone: "Main",
            Description: "Displays synced Vimeo, YouTube, or HLS media elements."
        ),
        ["events.upcoming-events"] = new(
            "events.upcoming-events",
            "Upcoming Events & Registration",
            "Live Modules",
            RequiresInteractivity: false,
            typeof(UpcomingEventsCmsBlock),
            SupportsSiteContext: false,
            DefaultZone: "Main",
            Description: "Live published events from the Events module with RSVP links.",
            SettingFields: CmsBlockSchemaCatalog.LiveListFields
        ),
        ["finance.giving-campaigns"] = new(
            "finance.giving-campaigns",
            "Giving & Fundraising Campaigns",
            "Live Modules",
            RequiresInteractivity: false,
            typeof(GivingCampaignsCmsBlock),
            SupportsSiteContext: true,
            DefaultZone: "Main",
            Description: "Live fundraising campaigns with goal progress and giving links.",
            SettingFields: CmsBlockSchemaCatalog.LiveListFields
        ),
        ["groups.group-finder"] = new(
            "groups.group-finder",
            "Community Groups & Volunteer Finder",
            "Live Modules",
            RequiresInteractivity: true,
            typeof(GroupFinderCmsBlock),
            SupportsSiteContext: true,
            DefaultZone: "Main",
            Description: "Searchable directory of public groups and volunteer teams.",
            SettingFields: CmsBlockSchemaCatalog.LiveListFields
        ),
        ["commerce.storefront-showcase"] = new(
            "commerce.storefront-showcase",
            "Storefront & Bookable Services",
            "Live Modules",
            RequiresInteractivity: false,
            typeof(StorefrontShowcaseCmsBlock),
            SupportsSiteContext: false,
            DefaultZone: "Main",
            Description: "Live public products and bookable services from Commerce.",
            SettingFields: CmsBlockSchemaCatalog.LiveListFields
        ),
        ["lms.course-catalog"] = new(
            "lms.course-catalog",
            "Course Catalog & Learning",
            "Live Modules",
            RequiresInteractivity: false,
            typeof(CourseCatalogCmsBlock),
            SupportsSiteContext: false,
            DefaultZone: "Main",
            Description: "Live public learning programs and open classes from LMS.",
            SettingFields: CmsBlockSchemaCatalog.LiveListFields
        ),
        ["search.content-search"] = new(
            "search.content-search",
            "Site & Content Search",
            "Search",
            RequiresInteractivity: true,
            typeof(ContentSearchCmsBlock),
            SupportsSiteContext: false,
            DefaultZone: "Main",
            Description: "PostgreSQL full-text and fuzzy search across published content."
        ),
    };

    /// <summary>Gets all registered CMS block component descriptors.</summary>
    public IReadOnlyCollection<RuthBlockDescriptor> GetAll()
    {
        return _descriptors.Values;
    }

    /// <summary>Tries to resolve a compiled Blazor component descriptor by block type key.</summary>
    public bool TryGetDescriptor(string blockKey, out RuthBlockDescriptor? descriptor)
    {
        return _descriptors.TryGetValue(blockKey, out descriptor);
    }
}
