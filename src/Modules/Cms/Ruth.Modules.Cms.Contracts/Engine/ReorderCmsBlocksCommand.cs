using Ruth.SharedKernel.Messaging;

namespace Ruth.Modules.Cms.Contracts.Engine;

/// <summary>Reorders blocks inside a page zone according to the ordered block ID list.</summary>
public sealed record ReorderCmsBlocksCommand(
    Guid PageId,
    string Zone,
    IReadOnlyList<Guid> OrderedBlockIds
) : ICommand<IReadOnlyList<CmsBlockResponse>>;
