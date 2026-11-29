using Ruth.SharedKernel.Messaging;

namespace Ruth.Modules.Cms.Contracts.Engine;

/// <summary>Deletes a CMS page and its scoped page blocks.</summary>
public sealed record DeleteCmsPageCommand(Guid PageId) : ICommand;
