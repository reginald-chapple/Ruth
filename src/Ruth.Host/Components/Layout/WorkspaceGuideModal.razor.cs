using Microsoft.AspNetCore.Components;

namespace Ruth.Host.Components.Layout;

/// <summary>Context-aware interactive back-office guide and quick-start walkthrough modal.</summary>
public sealed partial class WorkspaceGuideModal : ComponentBase
{
    private enum GuideTab
    {
        CurrentPage,
        Walkthrough,
    }

    private readonly HashSet<string> _completedSteps = new(StringComparer.Ordinal);
    private bool _isOpen;
    private GuideTab _activeTab = GuideTab.CurrentPage;
    private WorkspaceGuideCatalog.GuideTopic _currentTopic =
        WorkspaceGuideCatalog.ResolveTopicForPath("/");

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    /// <summary>Opens the guide initialized to the current route's contextual help.</summary>
    public void Open()
    {
        var relative = NavigationManager.ToBaseRelativePath(NavigationManager.Uri);
        _currentTopic = WorkspaceGuideCatalog.ResolveTopicForPath(relative);
        _activeTab = GuideTab.CurrentPage;
        _isOpen = true;
        StateHasChanged();
    }

    /// <summary>Closes the guide dialog.</summary>
    public void Close()
    {
        _isOpen = false;
        StateHasChanged();
    }

    private void ToggleStep(string stepId, bool isChecked)
    {
        _ = isChecked ? _completedSteps.Add(stepId) : _completedSteps.Remove(stepId);
    }

    private void NavigateAndClose(string href)
    {
        _isOpen = false;
        NavigationManager.NavigateTo(href);
    }
}
