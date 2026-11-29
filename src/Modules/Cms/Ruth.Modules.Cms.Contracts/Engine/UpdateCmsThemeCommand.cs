using Ruth.SharedKernel.Messaging;

namespace Ruth.Modules.Cms.Contracts.Engine;

/// <summary>Updates a CMS theme's metadata, design tokens, and custom CSS.</summary>
public sealed record UpdateCmsThemeCommand(
    Guid ThemeId,
    string Name,
    string? Description = null,
    IReadOnlyDictionary<string, string>? CssCustomProperties = null,
    string? CustomCss = null,
    bool IsActive = true
) : ICommand<CmsThemeResponse>;
