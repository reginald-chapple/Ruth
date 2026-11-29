namespace Ruth.Host.Components.Layout;

internal static class WorkspaceGuideCatalog
{
    internal sealed record GuideAction(string Label, string Href, string Description);

    internal sealed record GuideTopic(
        string Key,
        string Title,
        string Summary,
        IReadOnlyList<string> Steps,
        IReadOnlyList<GuideAction> NextActions
    );

    internal sealed record WalkthroughStep(
        string Id,
        string Title,
        string Description,
        string Href,
        string ActionLabel
    );

    public static IReadOnlyList<WalkthroughStep> WalkthroughSteps { get; } =
    [
        new(
            "branches",
            "1. Confirm Branches & Core Settings",
            "Verify your primary operating branch, time zone, and workspace locations before inviting staff.",
            "/admin/core/branches",
            "Open Branches"
        ),
        new(
            "people",
            "2. Add People & Households",
            "Create initial member, volunteer, and donor records in the People Directory.",
            "/crm/people",
            "Open People Directory"
        ),
        new(
            "finance",
            "3. Configure Funds & Tax Deductibility",
            "Set up tax-deductible funds, program fee accounts, and payment gateways.",
            "/finance/accounts",
            "Open Accounts & Funds"
        ),
        new(
            "cms",
            "4. Build a Public Site & Share Link",
            "Create a theme and site, publish a welcome block, preview it live, and generate a clickable ShortLink + QR code.",
            "/cms/sites",
            "Open CMS Sites Studio"
        ),
        new(
            "compliance",
            "5. Complete IRS & Payout Go-Live Checks",
            "Finish IRS tax-exempt verification, connect payouts, and attach your custom domain when ready to go live.",
            "/admin/compliance",
            "Open Compliance & Go-Live"
        ),
    ];

    private static readonly (string Prefix, GuideTopic Topic)[] _routeTopics =
    [
        (
            "/cms",
            new(
                "cms",
                "Sites, Theme Studio & Visual Page Builder",
                "Launch a real multi-page public website with curated theme presets, visual section editing, live module blocks, and shareable /go/ short links.",
                [
                    "Step 1: Open Theme Studio (/cms/themes) to pick or clone one of the 4 built-in presets and customize colors, fonts, dark mode, and header/footer styles with live preview.",
                    "Step 2: In Sites & Page Builder (/cms/sites), click Launch Complete Starter Website to provision a 6-page public site (Home, About, Events, Connect, Give, Contact) and optionally serve it at /.",
                    "Step 3: Compose pages visually by adding Design Blocks or Live Module Blocks (Events, Giving, Groups, Commerce, LMS), reorder sections, and watch the live side-by-side preview update instantly.",
                ],
                [
                    new(
                        "Sites & Page Builder",
                        "/cms/sites",
                        "Launch starter sites, compose pages, manage brand & /go/ links"
                    ),
                    new(
                        "Theme Studio",
                        "/cms/themes",
                        "Customize presets, color palettes, typography, and dark mode"
                    ),
                    new(
                        "Content & Media",
                        "/cms/content",
                        "Manage content channels, media assets, and datasets"
                    ),
                ]
            )
        ),
        (
            "/crm",
            new(
                "crm",
                "People Directory & Households (CRM)",
                "Manage individual profiles, household relationships, deduplication queues, and custom attributes.",
                [
                    "Use People Directory to search, filter, and add members, volunteers, or donors.",
                    "Review Duplicate Queue periodically and merge records safely without losing history.",
                ],
                [
                    new("People Directory", "/crm/people", "Search and create person records"),
                    new(
                        "Duplicate Queue",
                        "/crm/duplicates",
                        "Resolve potential duplicate profiles"
                    ),
                ]
            )
        ),
        (
            "/groups",
            new(
                "groups",
                "Groups, Teams & Volunteer Scheduling",
                "Organize ministries, chapters, committees, and volunteer shift schedules.",
                [
                    "Define Group Types first if you need custom roles or attendance rules.",
                    "Use the Placement Board and Shift Scheduler to assign volunteers and track requirements.",
                ],
                [
                    new("Group Explorer", "/groups", "Browse and manage the group hierarchy"),
                    new(
                        "Shift Scheduler",
                        "/groups/scheduler",
                        "Schedule volunteer shifts and coverage"
                    ),
                ]
            )
        ),
        (
            "/finance",
            new(
                "finance",
                "Finance, Funds, Receipts & Assistance",
                "Track tax-deductible donations, non-deductible program fees, batches, statements, and assistance cases.",
                [
                    "Configure Accounts & Funds with per-account tax-deductibility flags before recording transactions.",
                    "Use Batches & Transactions to reconcile gifts and Statements to generate year-end tax receipts.",
                ],
                [
                    new(
                        "Accounts & Funds",
                        "/finance/accounts",
                        "Configure funds and deductibility rules"
                    ),
                    new(
                        "Tax Receipts",
                        "/finance/statements",
                        "Generate donor statements and receipts"
                    ),
                ]
            )
        ),
        (
            "/admin/compliance",
            new(
                "compliance",
                "Compliance, Domains & Go-Live",
                "Track IRS tax-exempt verification, Stripe Connect payout onboarding, and custom domain DNS verification.",
                [
                    "Sandbox workspaces let you configure and test safely before enabling live payouts or bulk outbound messaging.",
                    "Complete IRS verification, payout onboarding, and domain checks here to transition to Live.",
                ],
                [
                    new(
                        "Compliance Status",
                        "/admin/compliance",
                        "Review verification and Go-Live readiness"
                    ),
                    new("Branches & Sites", "/admin/core/branches", "Manage operating locations"),
                ]
            )
        ),
    ];

    private static readonly GuideTopic _defaultTopic = new(
        "overview",
        "Workspace Navigation & Quick Tips",
        "Your workspace keeps navigation out of the way by default so you have full room for back-office tables and builders.",
        [
            "Icon Rail: Hover any left-sidebar icon to see its section name, click an icon to expand the sidebar, or toggle it with the top-left panel button.",
            "Spotlight Search: Press Cmd+K (Mac) or Ctrl+K (Windows/Linux) or click Search in the top bar to jump anywhere.",
            "Account & Sign Out: Your username, Account password page, and Sign Out button are always in the top-right bar.",
        ],
        [
            new("People Directory", "/crm/people", "Manage contacts and households"),
            new("CMS Sites Studio", "/cms/sites", "Build public pages and shareable links"),
            new("Compliance & Go-Live", "/admin/compliance", "Check Sandbox and Live readiness"),
        ]
    );

    public static GuideTopic ResolveTopicForPath(string? relativePath)
    {
        var normalized = string.IsNullOrWhiteSpace(relativePath)
            ? "/"
            : "/" + relativePath.TrimStart('/');

        foreach (var (prefix, topic) in _routeTopics)
        {
            if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return topic;
            }
        }

        return _defaultTopic;
    }
}
