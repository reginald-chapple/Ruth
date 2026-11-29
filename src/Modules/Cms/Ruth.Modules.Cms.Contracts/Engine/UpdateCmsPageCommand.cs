using Ruth.SharedKernel.Messaging;

namespace Ruth.Modules.Cms.Contracts.Engine;

/// <summary>Updates a CMS page's metadata, layout, navigation visibility, primary route, and published status.</summary>
public sealed record UpdateCmsPageCommand(
    Guid PageId,
    string InternalName,
    string PageTitle,
    string? BrowserTitle = null,
    string? Description = null,
    Guid? LayoutId = null,
    int Order = 0,
    PageNavDisplayMode DisplayInNavWhen = PageNavDisplayMode.WhenAllowed,
    bool IsPublished = true,
    string? PrimaryRoute = null
) : ICommand<CmsPageResponse>;
