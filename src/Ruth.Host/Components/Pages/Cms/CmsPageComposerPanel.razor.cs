using System.Globalization;
using Microsoft.AspNetCore.Components;
using Ruth.Host.Components.Cms;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.SharedKernel.Messaging;

namespace Ruth.Host.Components.Pages.Cms;

/// <summary>Code-behind for the visual CMS Page and Section Composer with live responsive iframe preview.</summary>
public sealed partial class CmsPageComposerPanel : ComponentBase
{
    private bool _showNewPageForm;
    private string _newPageTitle = "Our Impact";
    private string _newPageRoute = "impact";
    private Guid _newPageLayoutId;

    private Guid? _loadedPageId;
    private string _editPageTitle = string.Empty;
    private string _editPageRoute = string.Empty;
    private string _editPageDescription = string.Empty;
    private Guid _editPageLayoutId;
    private bool _editPagePublished = true;

    private string _addBlockTypeKey = "cms.hero";
    private string _addBlockZone = "Main";
    private string _addBlockName = "New Section";
    private Guid? _editingBlockId;
    private string _viewport = "desktop";
    private bool _pagesOpen = true;
    private bool _blocksOpen = true;
    private bool _editorOpen = true;

    [Inject]
    private ICommandDispatcher CommandDispatcher { get; set; } = default!;

    [Inject]
    private RuthBlockComponentRegistry BlockRegistry { get; set; } = default!;

    [Parameter, EditorRequired]
    public CmsSiteResponse Site { get; set; } = default!;

    [Parameter]
    public IReadOnlyList<CmsLayoutResponse> Layouts { get; set; } = [];

    [Parameter]
    public IReadOnlyList<CmsPageResponse> Pages { get; set; } = [];

    [Parameter]
    public Guid? SelectedPageId { get; set; }

    [Parameter]
    public IReadOnlyList<CmsBlockResponse> Blocks { get; set; } = [];

    [Parameter]
    public int PreviewVersion { get; set; }

    [Parameter]
    public EventCallback<Guid> OnSelectPage { get; set; }

    [Parameter]
    public EventCallback<(bool Ok, string Message)> OnMutated { get; set; }

    private CmsPageResponse? SelectedPage =>
        SelectedPageId is { } pid ? Pages.FirstOrDefault(p => p.Id == pid) : null;

    private CmsBlockResponse? EditingBlock =>
        _editingBlockId is { } bid ? Blocks.FirstOrDefault(b => b.Id == bid) : null;

    private IReadOnlyList<string> ActiveZones
    {
        get
        {
            var layout =
                SelectedPage is { } page ? Layouts.FirstOrDefault(l => l.Id == page.LayoutId)
                : Layouts.Count > 0 ? Layouts[0]
                : null;
            return layout is { Zones.Count: > 0 }
                ? layout.Zones
                : ["Hero", "Main", "Sidebar", "Bottom"];
        }
    }

    private IEnumerable<IGrouping<string, RuthBlockDescriptor>> GroupedBlockDescriptors =>
        BlockRegistry
            .GetAll()
            .OrderBy(static d => d.Category, StringComparer.Ordinal)
            .ThenBy(static d => d.DisplayName, StringComparer.Ordinal)
            .GroupBy(static d => d.Category, StringComparer.Ordinal);

    private string PreviewUrl
    {
        get
        {
            var route = SelectedPage is { Routes.Count: > 0 }
                ? SelectedPage.Routes[0].Route
                : string.Empty;
            return string.IsNullOrEmpty(route)
                ? $"/cms/preview/{Site.Slug}/"
                : $"/cms/preview/{Site.Slug}/{route}";
        }
    }

    private string FullPreviewUrl => PreviewUrl;
    private string IframePreviewUrl =>
        $"{PreviewUrl}?embed=1&v={PreviewVersion.ToString(CultureInfo.InvariantCulture)}";

    protected override void OnParametersSet()
    {
        if (_newPageLayoutId == Guid.Empty && Layouts.Count > 0)
        {
            _newPageLayoutId = Layouts[0].Id;
        }

        if (SelectedPage is { } page && _loadedPageId != page.Id)
        {
            _loadedPageId = page.Id;
            _editPageTitle = page.PageTitle;
            _editPageRoute = page.Routes.Count > 0 ? page.Routes[0].Route : string.Empty;
            _editPageDescription = page.Description ?? string.Empty;
            _editPageLayoutId = page.LayoutId;
            _editPagePublished = page.IsPublished;
            _editingBlockId = Blocks.Count > 0 ? Blocks[0].Id : null;
        }
        else if (_editingBlockId is { } bid && !Blocks.Any(b => b.Id == bid))
        {
            _editingBlockId = Blocks.Count > 0 ? Blocks[0].Id : null;
        }
    }

    private void ToggleNewPageForm()
    {
        _showNewPageForm = !_showNewPageForm;
    }

    private void SetViewport(string viewport)
    {
        _viewport = viewport;
    }

    private void SelectBlockForEditing(Guid blockId)
    {
        _editingBlockId = blockId;
        _editorOpen = true;
    }

    private async Task CreatePageAsync()
    {
        var layoutId =
            _newPageLayoutId != Guid.Empty ? _newPageLayoutId
            : Layouts.Count > 0 ? Layouts[0].Id
            : Guid.Empty;
        if (layoutId == Guid.Empty)
        {
            await OnMutated.InvokeAsync((false, "Site has no layout template yet."));
            return;
        }

        var res = await CommandDispatcher.SendAsync<CreateCmsPageCommand, CmsPageResponse>(
            new CreateCmsPageCommand(
                Site.Id,
                layoutId,
                _newPageTitle,
                _newPageTitle,
                Order: Pages.Count,
                DisplayInNavWhen: PageNavDisplayMode.Always,
                IsPublished: true,
                Routes: [_newPageRoute]
            )
        );
        if (res.IsSuccess)
        {
            _showNewPageForm = false;
            await OnSelectPage.InvokeAsync(res.Value.Id);
        }

        await OnMutated.InvokeAsync(
            res.IsSuccess
                ? (true, $"Created page '{res.Value.PageTitle}'.")
                : (false, res.PrimaryError.Description)
        );
    }

    private async Task SavePageSettingsAsync()
    {
        if (SelectedPage is not { } page)
        {
            return;
        }

        var res = await CommandDispatcher.SendAsync<UpdateCmsPageCommand, CmsPageResponse>(
            new UpdateCmsPageCommand(
                page.Id,
                _editPageTitle,
                _editPageTitle,
                BrowserTitle: _editPageTitle,
                Description: _editPageDescription,
                LayoutId: _editPageLayoutId,
                Order: page.Order,
                DisplayInNavWhen: page.DisplayInNavWhen,
                IsPublished: _editPagePublished,
                PrimaryRoute: _editPageRoute
            )
        );
        await OnMutated.InvokeAsync(
            res.IsSuccess
                ? (true, $"Updated page '{res.Value.PageTitle}'.")
                : (false, res.PrimaryError.Description)
        );
    }

    private async Task DeleteSelectedPageAsync()
    {
        if (SelectedPage is not { } page)
        {
            return;
        }

        var res = await CommandDispatcher.SendAsync(new DeleteCmsPageCommand(page.Id));
        await OnMutated.InvokeAsync(
            res.IsSuccess
                ? (true, $"Deleted page '{page.PageTitle}'.")
                : (false, res.PrimaryError.Description)
        );
    }

    private async Task AddBlockAsync()
    {
        if (SelectedPageId is not { } pageId)
        {
            return;
        }

        var (ok, message, newId) = await CmsSitesStudioHelper.AddBlockWithDefaultsAsync(
            CommandDispatcher,
            BlockRegistry,
            pageId,
            _addBlockTypeKey,
            _addBlockZone,
            _addBlockName,
            Blocks.Count
        );
        if (ok && newId is { } bid)
        {
            _editingBlockId = bid;
        }

        await OnMutated.InvokeAsync((ok, message));
    }

    private async Task MoveBlockAsync(CmsBlockResponse block, int delta)
    {
        if (SelectedPageId is not { } pageId)
        {
            return;
        }

        var (ok, message) = await CmsSitesStudioHelper.MoveBlockAsync(
            CommandDispatcher,
            pageId,
            Blocks,
            block,
            delta
        );
        if (!string.IsNullOrEmpty(message))
        {
            await OnMutated.InvokeAsync((ok, message));
        }
    }

    private async Task HandleBlockSavedAsync((bool Ok, string Message, bool Deleted) result)
    {
        if (result.Deleted)
        {
            _editingBlockId = null;
        }

        await OnMutated.InvokeAsync((result.Ok, result.Message));
    }
}
