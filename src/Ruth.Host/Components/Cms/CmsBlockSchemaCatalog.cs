namespace Ruth.Host.Components.Cms;

/// <summary>Typed setting field schemas for built-in Design and Live Module CMS blocks.</summary>
internal static class CmsBlockSchemaCatalog
{
    public static IReadOnlyList<CmsBlockSettingField> HeroFields { get; } =
    [
        new("Eyebrow", "Eyebrow Badge", "Community Impact"),
        new("Headline", "Headline", "Serving our community together"),
        new(
            "Subtitle",
            "Subtitle",
            "Discover programs, events, volunteer teams, and ways to give.",
            IsMultiline: true
        ),
        new("PrimaryCtaLabel", "Primary Button Label", "Support Our Mission"),
        new("PrimaryCtaHref", "Primary Button Link", "/give"),
        new("SecondaryCtaLabel", "Secondary Button Label", "Upcoming Events"),
        new("SecondaryCtaHref", "Secondary Button Link", "/events"),
        new("Alignment", "Alignment", "left", Options: ["left", "center"]),
        new("Variant", "Height Variant", "full", Options: ["full", "compact"]),
    ];

    public static IReadOnlyList<CmsBlockSettingField> FeatureGridFields { get; } =
    [
        new("Heading", "Section Heading", "How We Serve"),
        new("Subheading", "Section Subheading", "Practical programs built for lasting impact."),
        new("Card1Title", "Card 1 Title", "Community Care"),
        new(
            "Card1Body",
            "Card 1 Description",
            "Direct support for local households.",
            IsMultiline: true
        ),
        new("Card1Href", "Card 1 Link", "/about"),
        new("Card2Title", "Card 2 Title", "Events & Workshops"),
        new(
            "Card2Body",
            "Card 2 Description",
            "Open community gatherings all year.",
            IsMultiline: true
        ),
        new("Card2Href", "Card 2 Link", "/events"),
        new("Card3Title", "Card 3 Title", "Volunteer Teams"),
        new(
            "Card3Body",
            "Card 3 Description",
            "Join neighbors serving together.",
            IsMultiline: true
        ),
        new("Card3Href", "Card 3 Link", "/connect"),
    ];

    public static IReadOnlyList<CmsBlockSettingField> SplitMediaFields { get; } =
    [
        new("Eyebrow", "Eyebrow", "Our Story"),
        new("Heading", "Heading", "Rooted in neighborhood partnerships"),
        new(
            "Body",
            "Body Copy",
            "Share your organization's story, values, and impact here.",
            IsMultiline: true
        ),
        new("CtaLabel", "Button Label", "Get Involved"),
        new("CtaHref", "Button Link", "/connect"),
        new("ImageUrl", "Image URL (optional)"),
        new("VisualTitle", "Fallback Spotlight Title", "Transparent Stewardship"),
        new(
            "VisualCaption",
            "Fallback Spotlight Caption",
            "Clear reporting for every donor and partner.",
            IsMultiline: true
        ),
    ];

    public static IReadOnlyList<CmsBlockSettingField> StatsBarFields { get; } =
    [
        new("Stat1Value", "Stat 1 Value", "1,400+"),
        new("Stat1Label", "Stat 1 Label", "Households Served"),
        new("Stat2Value", "Stat 2 Value", "320"),
        new("Stat2Label", "Stat 2 Label", "Active Volunteers"),
        new("Stat3Value", "Stat 3 Value", "94%"),
        new("Stat3Label", "Stat 3 Label", "Direct Program Funding"),
        new("Stat4Value", "Stat 4 Value", "24"),
        new("Stat4Label", "Stat 4 Label", "Community Partners"),
    ];

    public static IReadOnlyList<CmsBlockSettingField> CtaBannerFields { get; } =
    [
        new("Headline", "Headline", "Partner with us today"),
        new(
            "Body",
            "Supporting Copy",
            "Every gift sustains vital local programs.",
            IsMultiline: true
        ),
        new("ButtonLabel", "Button Label", "Give Now"),
        new("ButtonHref", "Button Link", "/give"),
    ];

    public static IReadOnlyList<CmsBlockSettingField> FaqFields { get; } =
    [
        new("Heading", "Heading", "Frequently Asked Questions"),
        new("Q1", "Question 1", "Are gifts tax-deductible?"),
        new(
            "A1",
            "Answer 1",
            "Yes, charitable contributions receive official tax statements.",
            IsMultiline: true
        ),
        new("Q2", "Question 2", "How can I volunteer?"),
        new(
            "A2",
            "Answer 2",
            "Browse open teams on our Connect page to sign up.",
            IsMultiline: true
        ),
        new("Q3", "Question 3", "Where do events take place?"),
        new(
            "A3",
            "Answer 3",
            "Each event listing includes location details and online RSVP.",
            IsMultiline: true
        ),
    ];

    public static IReadOnlyList<CmsBlockSettingField> ContactCardFields { get; } =
    [
        new("Heading", "Heading", "Reach Our Team"),
        new("Email", "Contact Email", "hello@example.org"),
        new("Phone", "Phone Number", "(555) 010-2026"),
        new("Address", "Street Address", "100 Community Way"),
        new("Hours", "Office Hours", "Mon–Fri · 9:00 AM – 5:00 PM"),
        new("CtaLabel", "Button Label", "Explore Opportunities"),
        new("CtaHref", "Button Link", "/engagement/opportunities"),
    ];

    public static IReadOnlyList<CmsBlockSettingField> LiveListFields { get; } =
    [
        new("Heading", "Section Heading", "Featured Items"),
        new("Subheading", "Section Subheading", ""),
        new("MaxItems", "Maximum Items", "6"),
    ];

    public static IReadOnlyList<CmsBlockSettingField> ChannelFeedFields { get; } =
    [new("ChannelSlug", "Content Channel Slug", "")];
}
