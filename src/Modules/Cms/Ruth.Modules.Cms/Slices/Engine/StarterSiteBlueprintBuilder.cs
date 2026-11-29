using Ruth.Modules.Cms.Contracts.Engine;

namespace Ruth.Modules.Cms.Slices.Engine;

internal static class StarterSiteBlueprintBuilder
{
    public sealed record LayoutSpec(string Name, string Slug, string FileName, string[] Zones);

    public sealed record BlockSpec(
        string BlockTypeKey,
        string Zone,
        string Name,
        IReadOnlyDictionary<string, string?> Settings,
        string? ApprovedHtml = null
    );

    public sealed record PageSpec(
        string InternalName,
        string PageTitle,
        string Route,
        string LayoutSlug,
        string Description,
        int Order,
        bool IsDefault,
        IReadOnlyList<BlockSpec> Blocks
    );

    public static IReadOnlyList<LayoutSpec> BuildLayouts()
    {
        return
        [
            new("Landing", "landing", "Landing", ["Hero", "Main", "Bottom"]),
            new("Standard", "standard", "Standard", ["Hero", "Main", "Bottom"]),
            new("Sidebar", "sidebar", "Sidebar", ["Hero", "Main", "Sidebar", "Bottom"]),
            new("Article", "article", "Article", ["Hero", "Main", "Bottom"]),
            new("Portal", "portal", "Portal", ["Hero", "Main", "Sidebar", "Bottom"]),
        ];
    }

    public static CmsSiteBrandingDto BuildDefaultBranding(
        string siteName,
        string? tagline,
        string? footerTaxNotice,
        bool serveAtRoot
    )
    {
        return new(
            ServeAtRoot: serveAtRoot,
            Tagline: string.IsNullOrWhiteSpace(tagline)
                ? "Serving our community with transparency, care, and lasting impact."
                : tagline.Trim(),
            HeaderCtaLabel: "Give Now",
            HeaderCtaHref: "/give",
            ShowThemeToggle: true,
            ShowMemberSignIn: true,
            DefaultColorMode: "light",
            FooterAbout: $"{siteName.Trim()} connects neighbors, volunteers, and supporters around practical community programs.",
            FooterEmail: "hello@example.org",
            FooterPhone: "(555) 010-2026",
            FooterAddress: "100 Community Way, Suite 200",
            FooterTaxNotice: string.IsNullOrWhiteSpace(footerTaxNotice)
                ? $"{siteName.Trim()} is a recognized tax-exempt charitable organization. Contributions are tax-deductible as allowed by law."
                : footerTaxNotice.Trim(),
            SeoDescription: $"{siteName.Trim()} — community programs, upcoming events, volunteer opportunities, and online giving."
        );
    }

    public static IReadOnlyList<PageSpec> BuildPages(string siteName)
    {
        var safeName = siteName.Trim();
        return
        [
            BuildHomePage(safeName),
            BuildAboutPage(safeName),
            BuildEventsPage(),
            BuildConnectPage(),
            BuildGivePage(safeName),
            BuildContactPage(safeName),
        ];
    }

    private static PageSpec BuildHomePage(string siteName)
    {
        return new(
            "Home",
            siteName,
            string.Empty,
            "landing",
            $"Welcome to {siteName}. Discover programs, events, volunteer groups, and ways to give.",
            Order: 0,
            IsDefault: true,
            Blocks:
            [
                BuildHomeHero(siteName),
                BuildHomeStats(),
                BuildHomePillars(),
                new(
                    "events.upcoming-events",
                    "Main",
                    "Upcoming Community Events",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Heading"] = "Upcoming Events",
                        ["Subheading"] = "RSVP or register online in seconds.",
                        ["MaxItems"] = "3",
                    }
                ),
                new(
                    "cms.cta-banner",
                    "Bottom",
                    "Give Call to Action",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Headline"] = "Every contribution fuels direct neighborhood impact",
                        ["Body"] =
                            "Make a one-time or recurring tax-deductible gift with instant receipting and transparent stewardship.",
                        ["ButtonLabel"] = "Give Today",
                        ["ButtonHref"] = "/give",
                    }
                ),
            ]
        );
    }

    private static BlockSpec BuildHomeHero(string siteName)
    {
        return new(
            "cms.hero",
            "Hero",
            "Primary Hero",
            new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["Eyebrow"] = "Community Impact Platform",
                ["Headline"] = $"Building stronger neighborhoods together at {siteName}",
                ["Subtitle"] =
                    "Join local programs, register for upcoming events, volunteer alongside neighbors, and support transparent, high-impact community initiatives.",
                ["PrimaryCtaLabel"] = "Support Our Mission",
                ["PrimaryCtaHref"] = "/give",
                ["SecondaryCtaLabel"] = "Upcoming Events",
                ["SecondaryCtaHref"] = "/events",
                ["Alignment"] = "left",
            }
        );
    }

    private static BlockSpec BuildHomeStats()
    {
        return new(
            "cms.stats-bar",
            "Main",
            "Annual Impact Metrics",
            new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["Stat1Value"] = "1,400+",
                ["Stat1Label"] = "Households Served",
                ["Stat2Value"] = "320",
                ["Stat2Label"] = "Active Volunteers",
                ["Stat3Value"] = "94%",
                ["Stat3Label"] = "Direct Program Funding",
                ["Stat4Value"] = "24",
                ["Stat4Label"] = "Neighborhood Partners",
            }
        );
    }

    private static BlockSpec BuildHomePillars()
    {
        return new(
            "cms.feature-grid",
            "Main",
            "Core Community Pillars",
            new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["Heading"] = "How we make a difference",
                ["Subheading"] =
                    "Every program is designed around dignity, measurable outcomes, and open community participation.",
                ["Card1Title"] = "Community Care & Aid",
                ["Card1Body"] =
                    "Direct household assistance, resource navigation, and seasonal support coordinated with local partners.",
                ["Card1Href"] = "/about",
                ["Card1LinkLabel"] = "Learn about our mission",
                ["Card2Title"] = "Gatherings & Workshops",
                ["Card2Body"] =
                    "Open community events, educational workshops, and family-friendly gatherings throughout the year.",
                ["Card2Href"] = "/events",
                ["Card2LinkLabel"] = "Browse events",
                ["Card3Title"] = "Volunteer Teams & Groups",
                ["Card3Body"] =
                    "Find a local team or small group where your skills and availability create real impact.",
                ["Card3Href"] = "/connect",
                ["Card3LinkLabel"] = "Explore groups",
            }
        );
    }

    private static PageSpec BuildAboutPage(string siteName)
    {
        return new(
            "About",
            "About Us",
            "about",
            "standard",
            $"Learn about the mission, values, and transparency of {siteName}.",
            Order: 1,
            IsDefault: false,
            Blocks:
            [
                new(
                    "cms.hero",
                    "Hero",
                    "About Hero",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Eyebrow"] = "Our Mission & Story",
                        ["Headline"] = "Rooted in service, accountable to our community",
                        ["Subtitle"] =
                            $"{siteName} exists to mobilize neighbors, steward resources faithfully, and deliver measurable long-term support.",
                        ["Alignment"] = "left",
                        ["Variant"] = "compact",
                    }
                ),
                new(
                    "cms.split-media",
                    "Main",
                    "Mission Overview",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Eyebrow"] = "Why We Exist",
                        ["Heading"] = "Practical care backed by local relationships",
                        ["Body"] =
                            "We believe lasting transformation happens when organizations listen first, collaborate with local leaders, and report outcomes openly.",
                        ["CtaLabel"] = "Join a Volunteer Team",
                        ["CtaHref"] = "/connect",
                        ["VisualTitle"] = "100% Community Focused",
                        ["VisualCaption"] =
                            "Annual impact statements and audited stewardship reports shared openly with every donor and member.",
                    }
                ),
                new(
                    "cms.html-content",
                    "Main",
                    "Our Values",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase),
                    ApprovedHtml: "<h2>Our Guiding Commitments</h2><p>We uphold radical hospitality, financial transparency, and measurable program stewardship across every branch and initiative.</p><ul><li><strong>Dignity First:</strong> Every person is welcomed as a neighbor, never a number.</li><li><strong>Transparent Giving:</strong> Clear separation between tax-deductible charitable funds and program fees.</li><li><strong>Local Leadership:</strong> Volunteer teams empowered with modern tools and clear communication.</li></ul>"
                ),
                BuildAboutFaq(),
            ]
        );
    }

    private static BlockSpec BuildAboutFaq()
    {
        return new(
            "cms.faq-accordion",
            "Bottom",
            "Frequently Asked Questions",
            new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["Heading"] = "Frequently Asked Questions",
                ["Q1"] = "How are donations used?",
                ["A1"] =
                    "Designated gifts go directly to the fund you choose, and year-end tax statements are provided automatically.",
                ["Q2"] = "How can I volunteer?",
                ["A2"] =
                    "Visit our Connect page to browse active volunteer teams and sign up for an upcoming shift.",
                ["Q3"] = "Are events open to the public?",
                ["A3"] =
                    "Yes! Most community gatherings and workshops welcome newcomers—simply RSVP from our Events page.",
            }
        );
    }

    private static PageSpec BuildEventsPage()
    {
        return new(
            "Events",
            "Events & Calendar",
            "events",
            "standard",
            "Explore upcoming community events, workshops, and open registrations.",
            Order: 2,
            IsDefault: false,
            Blocks:
            [
                new(
                    "cms.hero",
                    "Hero",
                    "Events Hero",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Eyebrow"] = "Calendar & Gatherings",
                        ["Headline"] = "Upcoming Events & Registrations",
                        ["Subtitle"] =
                            "Find workshops, volunteer orientations, and community gatherings near you.",
                        ["Variant"] = "compact",
                    }
                ),
                new(
                    "events.upcoming-events",
                    "Main",
                    "All Upcoming Events",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Heading"] = "Open Calendar",
                        ["Subheading"] =
                            "Select any event below to view details or register online.",
                        ["MaxItems"] = "12",
                    }
                ),
            ]
        );
    }

    private static PageSpec BuildConnectPage()
    {
        return new(
            "Connect",
            "Groups & Volunteering",
            "connect",
            "standard",
            "Connect with neighborhood groups, ministry or program teams, and volunteer shifts.",
            Order: 3,
            IsDefault: false,
            Blocks:
            [
                new(
                    "cms.hero",
                    "Hero",
                    "Connect Hero",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Eyebrow"] = "Get Involved",
                        ["Headline"] = "Find Your Group or Volunteer Team",
                        ["Subtitle"] =
                            "Search open community groups, serving teams, and local chapters.",
                        ["Variant"] = "compact",
                    }
                ),
                new(
                    "groups.group-finder",
                    "Main",
                    "Public Group Directory",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Heading"] = "Open Groups & Teams",
                        ["MaxItems"] = "12",
                    }
                ),
            ]
        );
    }

    private static PageSpec BuildGivePage(string siteName)
    {
        return new(
            "Give",
            "Give & Support",
            "give",
            "standard",
            $"Support {siteName} through active fundraising campaigns and tax-deductible giving.",
            Order: 4,
            IsDefault: false,
            Blocks:
            [
                new(
                    "cms.hero",
                    "Hero",
                    "Giving Hero",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Eyebrow"] = "Generosity & Stewardship",
                        ["Headline"] = $"Partner with {siteName}",
                        ["Subtitle"] =
                            "Your tax-deductible gift directly sustains local programs, scholarships, and community relief.",
                        ["Variant"] = "compact",
                    }
                ),
                new(
                    "finance.giving-campaigns",
                    "Main",
                    "Active Fundraising Campaigns",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Heading"] = "Active Campaigns & Funds",
                        ["Subheading"] =
                            "Choose a campaign below to see progress and give securely.",
                        ["MaxItems"] = "6",
                    }
                ),
                new(
                    "cms.faq-accordion",
                    "Bottom",
                    "Giving Questions",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Heading"] = "Giving & Tax Receipt FAQ",
                        ["Q1"] = "Will I receive a tax receipt?",
                        ["A1"] =
                            "Yes. Charitable contributions are tracked by fund and summarized in an official annual giving statement.",
                        ["Q2"] = "Can I set up recurring giving?",
                        ["A2"] =
                            "Yes—select a recurring cadence inside any campaign giving portal or your supporter account.",
                    }
                ),
            ]
        );
    }

    private static PageSpec BuildContactPage(string siteName)
    {
        return new(
            "Contact",
            "Contact & Search",
            "contact",
            "sidebar",
            $"Reach out to {siteName}, view office hours, or search site resources.",
            Order: 5,
            IsDefault: false,
            Blocks:
            [
                new(
                    "cms.hero",
                    "Hero",
                    "Contact Hero",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Eyebrow"] = "We're Here to Help",
                        ["Headline"] = $"Connect with {siteName}",
                        ["Subtitle"] =
                            "Questions about programs, volunteering, or donations? Reach our team anytime.",
                        ["Variant"] = "compact",
                    }
                ),
                new(
                    "search.content-search",
                    "Main",
                    "Search Resources",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Placeholder"] = "Search pages, events, groups, or articles...",
                    }
                ),
                new(
                    "cms.contact-card",
                    "Sidebar",
                    "Office Details",
                    new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Heading"] = "Reach Our Team",
                        ["Email"] = "hello@example.org",
                        ["Phone"] = "(555) 010-2026",
                        ["Address"] = "100 Community Way, Suite 200",
                        ["Hours"] = "Mon–Fri · 9:00 AM – 5:00 PM",
                        ["CtaLabel"] = "Browse Open Opportunities",
                        ["CtaHref"] = "/engagement/opportunities",
                    }
                ),
            ]
        );
    }
}
