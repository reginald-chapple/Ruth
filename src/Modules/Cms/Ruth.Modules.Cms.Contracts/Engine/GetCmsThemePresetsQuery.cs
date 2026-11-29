using Ruth.SharedKernel.Messaging;

namespace Ruth.Modules.Cms.Contracts.Engine;

/// <summary>Returns the catalog of built-in curated CMS theme presets.</summary>
public sealed record GetCmsThemePresetsQuery() : IQuery<IReadOnlyList<CmsThemePresetDto>>;
