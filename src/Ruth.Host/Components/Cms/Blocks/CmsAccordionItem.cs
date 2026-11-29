namespace Ruth.Host.Components.Cms.Blocks;

/// <summary>Represents one collapsible item inside a Dynamic Accordion or FAQ Accordion CMS block.</summary>
public sealed class CmsAccordionItem
{
    /// <summary>Gets or sets the visible header title for the accordion row.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets the body text shown when the accordion row is expanded.</summary>
    public string Content { get; set; } = string.Empty;
}
