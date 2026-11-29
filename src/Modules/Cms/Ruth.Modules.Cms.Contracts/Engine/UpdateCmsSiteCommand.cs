using Ruth.SharedKernel.Messaging;

namespace Ruth.Modules.Cms.Contracts.Engine;

/// <summary>Updates an existing CMS site's metadata, theme assignment, default page, and brand/chrome configuration.</summary>
public sealed record UpdateCmsSiteCommand(
    Guid SiteId,
    string Name,
    string? Description = null,
    Guid? ThemeId = null,
    Guid? DefaultPageId = null,
    bool IsActive = true,
    CmsSiteBrandingDto? Branding = null
) : ICommand<CmsSiteResponse>;
