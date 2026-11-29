using Microsoft.AspNetCore.Components;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.SharedKernel.Messaging;

namespace Ruth.Host.Components.Pages.Cms;

/// <summary>Visual Theme Studio for browsing presets, cloning custom themes, and live-editing design tokens.</summary>
public sealed partial class CmsThemeStudio : ComponentBase
{
    private sealed record ColorTokenField(string Token, string Label, string Fallback);

    private static readonly ColorTokenField[] _lightColorFields =
    [
        new("--cms-primary", "Primary Brand", "#1d4ed8"),
        new("--cms-primary-hover", "Primary Hover", "#1e40af"),
        new("--cms-accent", "Accent", "#0ea5e9"),
        new("--cms-bg", "Page Background", "#f8fafc"),
        new("--cms-surface", "Card Surface", "#ffffff"),
        new("--cms-ink", "Body Text", "#0f172a"),
    ];

    private static readonly ColorTokenField[] _darkColorFields =
    [
        new("--cms-dark-bg", "Dark Page Bg", "#0b1120"),
        new("--cms-dark-surface", "Dark Card Surface", "#111827"),
        new("--cms-dark-ink", "Dark Text", "#f8fafc"),
        new("--cms-dark-border", "Dark Border", "#1f2937"),
    ];

    private IReadOnlyList<CmsThemeResponse> _themes = [];
    private IReadOnlyList<CmsSiteResponse> _sites = [];
    private Guid? _selectedThemeId;
    private Guid _applyToSiteId;
    private string _editName = string.Empty;
    private string _editDescription = string.Empty;
    private string _editCustomCss = string.Empty;
    private string _selectedFontPairing = "civic";
    private Dictionary<string, string> _editTokens = new(StringComparer.Ordinal);
    private bool _darkPreview;
    private string? _statusMessage;
    private bool _isError;

    [Inject]
    private IQueryDispatcher QueryDispatcher { get; set; } = default!;

    [Inject]
    private ICommandDispatcher CommandDispatcher { get; set; } = default!;

    private string PreviewSiteName =>
        _sites.FirstOrDefault(s => s.Id == _applyToSiteId)?.Name
        ?? (_sites.Count > 0 ? _sites[0].Name : "Community Foundation");

    protected override async Task OnInitializedAsync()
    {
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        var themesRes = await QueryDispatcher.QueryAsync<
            GetCmsThemesQuery,
            IReadOnlyList<CmsThemeResponse>
        >(new GetCmsThemesQuery(IncludeInactive: true));
        _themes = themesRes.IsSuccess ? themesRes.Value : [];

        var sitesRes = await QueryDispatcher.QueryAsync<
            GetCmsSitesQuery,
            IReadOnlyList<CmsSiteResponse>
        >(new GetCmsSitesQuery(IncludeInactive: true));
        _sites = sitesRes.IsSuccess ? sitesRes.Value : [];
        if (_applyToSiteId == Guid.Empty && _sites.Count > 0)
        {
            _applyToSiteId = _sites[0].Id;
        }

        var active =
            _selectedThemeId is { } tid ? _themes.FirstOrDefault(t => t.Id == tid)
            : _themes.Count > 0 ? _themes[0]
            : null;
        if (active is not null)
        {
            SelectTheme(active);
        }
    }

    private void SelectTheme(CmsThemeResponse theme)
    {
        _selectedThemeId = theme.Id;
        _editName = theme.Name;
        _editDescription = theme.Description ?? string.Empty;
        _editCustomCss = theme.CustomCss ?? string.Empty;
        _editTokens = new Dictionary<string, string>(
            theme.CssCustomProperties,
            StringComparer.Ordinal
        );
        _selectedFontPairing = DetectFontPairing(_editTokens);
    }

    private async Task SaveThemeAsync()
    {
        if (_selectedThemeId is not { } themeId)
        {
            return;
        }

        var res = await CommandDispatcher.SendAsync<UpdateCmsThemeCommand, CmsThemeResponse>(
            new UpdateCmsThemeCommand(
                themeId,
                _editName,
                _editDescription,
                _editTokens,
                _editCustomCss,
                IsActive: true
            )
        );
        SetStatus(
            res.IsSuccess,
            res.IsSuccess ? $"Saved theme '{res.Value.Name}'." : res.PrimaryError.Description
        );
        if (res.IsSuccess)
        {
            await ReloadAsync();
        }
    }

    private async Task CloneThemeAsync(CmsThemeResponse source)
    {
        var suffix = DateTimeOffset.UtcNow.ToString(
            "HHmmss",
            System.Globalization.CultureInfo.InvariantCulture
        );
        var res = await CommandDispatcher.SendAsync<CloneCmsThemeCommand, CmsThemeResponse>(
            new CloneCmsThemeCommand(
                Name: $"{source.Name} Custom",
                Slug: $"{source.Slug}-custom-{suffix}",
                SourceThemeId: source.Id,
                Description: source.Description
            )
        );
        SetStatus(
            res.IsSuccess,
            res.IsSuccess
                ? $"Cloned '{source.Name}' into '{res.Value.Name}'."
                : res.PrimaryError.Description
        );
        if (res.IsSuccess)
        {
            _selectedThemeId = res.Value.Id;
            await ReloadAsync();
        }
    }

    private async Task ApplyThemeToSiteAsync()
    {
        if (_selectedThemeId is not { } themeId)
        {
            return;
        }

        var site = _sites.FirstOrDefault(s => s.Id == _applyToSiteId);
        if (site is null)
        {
            SetStatus(ok: false, "Select a site first.");
            return;
        }

        var res = await CommandDispatcher.SendAsync<UpdateCmsSiteCommand, CmsSiteResponse>(
            new UpdateCmsSiteCommand(
                site.Id,
                site.Name,
                site.Description,
                ThemeId: themeId,
                DefaultPageId: site.DefaultPageId,
                IsActive: site.IsActive,
                Branding: site.Branding
            )
        );
        SetStatus(
            res.IsSuccess,
            res.IsSuccess
                ? $"Applied theme '{_editName}' to site '{site.Name}'."
                : res.PrimaryError.Description
        );
    }

    private void OnFontPairingChanged(ChangeEventArgs args)
    {
        _selectedFontPairing = args.Value?.ToString() ?? "civic";
        var (heading, body) = _selectedFontPairing switch
        {
            "editorial" => (
                "Georgia, 'Iowan Old Style', 'Times New Roman', serif",
                "system-ui, -apple-system, 'Segoe UI', sans-serif"
            ),
            "warm" => (
                "'Avenir Next', 'Segoe UI', system-ui, sans-serif",
                "'Segoe UI', system-ui, -apple-system, sans-serif"
            ),
            "minimal" => (
                "system-ui, -apple-system, 'Helvetica Neue', sans-serif",
                "system-ui, -apple-system, 'Helvetica Neue', sans-serif"
            ),
            _ => (
                "'Segoe UI', system-ui, -apple-system, sans-serif",
                "'Segoe UI', system-ui, -apple-system, sans-serif"
            ),
        };
        _editTokens["--cms-font-heading"] = heading;
        _editTokens["--cms-font-body"] = body;
    }

    private void OnRadiusChanged(ChangeEventArgs args)
    {
        var rad = args.Value?.ToString() ?? "12px";
        _editTokens["--cms-radius"] = rad;
        _editTokens["--cms-radius-lg"] = rad switch
        {
            "4px" => "8px",
            "8px" => "14px",
            "16px" => "24px",
            _ => "20px",
        };
    }

    private void TogglePreviewMode()
    {
        _darkPreview = !_darkPreview;
    }

    private string GetEditToken(string key, string fallback)
    {
        return _editTokens.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val)
            ? val
            : fallback;
    }

    private void SetEditToken(string key, string value)
    {
        _editTokens[key] = value.Trim();
        if (string.Equals(key, "--cms-primary", StringComparison.Ordinal))
        {
            var ink = GetEditToken("--cms-ink", "#0f172a");
            _editTokens["--cms-hero-bg"] =
                $"linear-gradient(135deg, {ink} 0%, {value.Trim()} 100%)";
        }
    }

    private static string GetThemeToken(CmsThemeResponse theme, string key, string fallback)
    {
        return
            theme.CssCustomProperties.TryGetValue(key, out var val)
            && !string.IsNullOrWhiteSpace(val)
            ? val
            : fallback;
    }

    private static string NormalizeHexForPicker(string value, string fallback)
    {
        return value.StartsWith('#') && value.Length == 7 ? value : fallback;
    }

    private static string DetectFontPairing(Dictionary<string, string> tokens)
    {
        var heading = tokens.GetValueOrDefault("--cms-font-heading") ?? string.Empty;
        return heading.Contains("Georgia", StringComparison.OrdinalIgnoreCase) ? "editorial"
            : heading.Contains("Avenir", StringComparison.OrdinalIgnoreCase) ? "warm"
            : heading.Contains("Helvetica", StringComparison.OrdinalIgnoreCase) ? "minimal"
            : "civic";
    }

    private void SetStatus(bool ok, string message)
    {
        _isError = !ok;
        _statusMessage = message;
    }
}
