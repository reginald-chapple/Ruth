namespace Ruth.Modules.Cms.Contracts.Engine;

/// <summary>Represents a link rendered in a public CMS site's navigation bar or footer.</summary>
public sealed record CmsNavItemDto(
    string Label,
    string Href,
    bool IsExternal = false,
    Guid? PageId = null,
    int Order = 0
);
