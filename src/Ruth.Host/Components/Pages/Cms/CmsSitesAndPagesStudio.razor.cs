using Microsoft.AspNetCore.Components;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.SharedKernel.Messaging;

namespace Ruth.Host.Components.Pages.Cms;

/// <summary>Visual CMS studio orchestrating Starter Site provisioning, Page Composer, Brand/Theme settings, and ShortLinks.</summary>
public sealed partial class CmsSitesAndPagesStudio : ComponentBase
{
    private IReadOnlyList<CmsSiteResponse> _sites = [];
    private IReadOnlyList<CmsThemeResponse> _themes = [];
    private IReadOnlyList<CmsLayoutResponse> _layouts = [];
    private IReadOnlyList<CmsPageResponse> _pages = [];
    private IReadOnlyList<CmsBlockResponse> _blocks = [];
    private IReadOnlyList<PageShortLinkResponse> _shortLinks = [];

    private Guid? _selectedSiteId;
    private Guid? _selectedPageId;
    private string _activeTab = "composer";
    private int _previewVersion = 1;
    private string? _statusMessage;
    private bool _isError;

    [Inject]
    private IQueryDispatcher QueryDispatcher { get; set; } = default!;

    private CmsSiteResponse? SelectedSite =>
        _selectedSiteId is { } sid ? _sites.FirstOrDefault(s => s.Id == sid) : null;

    protected override async Task OnInitializedAsync()
    {
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        var themesRes = await QueryDispatcher.QueryAsync<
            GetCmsThemesQuery,
            IReadOnlyList<CmsThemeResponse>
        >(new GetCmsThemesQuery(IncludeInactive: false));
        _themes = themesRes.IsSuccess ? themesRes.Value : [];

        var sitesRes = await QueryDispatcher.QueryAsync<
            GetCmsSitesQuery,
            IReadOnlyList<CmsSiteResponse>
        >(new GetCmsSitesQuery(IncludeInactive: true));
        _sites = sitesRes.IsSuccess ? sitesRes.Value : [];

        if (_sites.Count == 0)
        {
            _selectedSiteId = null;
            _selectedPageId = null;
            _layouts = [];
            _pages = [];
            _blocks = [];
            _shortLinks = [];
            return;
        }

        var targetSiteId =
            _selectedSiteId is { } sid && _sites.Any(s => s.Id == sid) ? sid : _sites[0].Id;
        await SelectSiteAsync(targetSiteId);
    }

    private async Task OnSiteDropdownChangedAsync(ChangeEventArgs args)
    {
        if (Guid.TryParse(args.Value?.ToString(), out var siteId))
        {
            await SelectSiteAsync(siteId);
        }
    }

    private async Task SelectSiteAsync(Guid siteId)
    {
        _selectedSiteId = siteId;

        var layoutsRes = await QueryDispatcher.QueryAsync<
            GetCmsLayoutsQuery,
            IReadOnlyList<CmsLayoutResponse>
        >(new GetCmsLayoutsQuery(siteId));
        _layouts = layoutsRes.IsSuccess ? layoutsRes.Value : [];

        var pagesRes = await QueryDispatcher.QueryAsync<
            GetCmsPagesQuery,
            IReadOnlyList<CmsPageResponse>
        >(new GetCmsPagesQuery(siteId, IncludeUnpublished: true));
        _pages = pagesRes.IsSuccess ? pagesRes.Value : [];

        var targetPageId =
            _selectedPageId is { } pid && _pages.Any(p => p.Id == pid) ? pid
            : _pages.Count > 0 ? _pages[0].Id
            : (Guid?)null;
        await SelectPageAsync(targetPageId);

        var linksRes = await QueryDispatcher.QueryAsync<
            GetPageShortLinksQuery,
            IReadOnlyList<PageShortLinkResponse>
        >(new GetPageShortLinksQuery(siteId));
        _shortLinks = linksRes.IsSuccess ? linksRes.Value : [];
    }

    private async Task SelectPageAsync(Guid pageId)
    {
        await SelectPageAsync((Guid?)pageId);
    }

    private async Task SelectPageAsync(Guid? pageId)
    {
        _selectedPageId = pageId;
        if (pageId is { } pid)
        {
            var blocksRes = await QueryDispatcher.QueryAsync<
                GetCmsBlocksQuery,
                IReadOnlyList<CmsBlockResponse>
            >(new GetCmsBlocksQuery(PageId: pid));
            _blocks = blocksRes.IsSuccess ? blocksRes.Value : [];
        }
        else
        {
            _blocks = [];
        }
    }

    private async Task HandleStarterProvisionedAsync(
        (bool Ok, string Message, Guid? CreatedSiteId) result
    )
    {
        SetStatus(result.Ok, result.Message);
        if (result.Ok && result.CreatedSiteId is { } newId)
        {
            _selectedSiteId = newId;
            _selectedPageId = null;
            _activeTab = "composer";
            _previewVersion++;
            await ReloadAsync();
        }
    }

    private async Task HandleMutatedAsync((bool Ok, string Message) result)
    {
        SetStatus(result.Ok, result.Message);
        if (result.Ok)
        {
            _previewVersion++;
            await ReloadAsync();
        }
    }

    private void SetStatus(bool ok, string message)
    {
        _isError = !ok;
        _statusMessage = message;
    }
}
