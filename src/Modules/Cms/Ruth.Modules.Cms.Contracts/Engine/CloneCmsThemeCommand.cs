using Ruth.SharedKernel.Messaging;

namespace Ruth.Modules.Cms.Contracts.Engine;

/// <summary>Clones a built-in theme preset or an existing CMS theme into a new customizable theme.</summary>
public sealed record CloneCmsThemeCommand(
    string Name,
    string Slug,
    Guid? SourceThemeId = null,
    string? PresetKey = null,
    string? Description = null
) : ICommand<CmsThemeResponse>;
