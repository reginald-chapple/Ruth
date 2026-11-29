namespace Ruth.Host.Components.Cms;

/// <summary>Describes a typed, human-friendly configuration field for a CMS block in the Visual Studio.</summary>
public sealed record CmsBlockSettingField(
    string Key,
    string Label,
    string DefaultValue = "",
    bool IsMultiline = false,
    IReadOnlyList<string>? Options = null
);
