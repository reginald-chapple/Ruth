using Ruth.SharedKernel.Messaging;

namespace Ruth.Modules.Cms.Contracts.Engine;

/// <summary>Deletes a CMS block and any associated HTML content revisions.</summary>
public sealed record DeleteCmsBlockCommand(Guid BlockId) : ICommand;
