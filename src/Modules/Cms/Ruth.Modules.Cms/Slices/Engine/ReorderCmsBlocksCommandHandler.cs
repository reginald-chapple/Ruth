using Microsoft.EntityFrameworkCore;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.Modules.Cms.Domain;
using Ruth.Modules.Cms.Infrastructure;
using Ruth.SharedKernel.Messaging;
using Ruth.SharedKernel.Results;

namespace Ruth.Modules.Cms.Slices.Engine;

internal sealed class ReorderCmsBlocksCommandHandler(CmsDbContext db)
    : ICommandHandler<ReorderCmsBlocksCommand, IReadOnlyList<CmsBlockResponse>>
{
    public async Task<Result<IReadOnlyList<CmsBlockResponse>>> HandleAsync(
        ReorderCmsBlocksCommand command,
        CancellationToken cancellationToken = default
    )
    {
        if (command.PageId == Guid.Empty || string.IsNullOrWhiteSpace(command.Zone))
        {
            return Result.Failure<IReadOnlyList<CmsBlockResponse>>(
                CmsErrors.Validation("Block.ReorderInvalid", "PageId and Zone are required.")
            );
        }

        var pageId = new CmsPageId(command.PageId);
        var normalizedZone = command.Zone.Trim();
        var blocks = await db.Blocks.Where(b => b.PageId == pageId).ToListAsync(cancellationToken);
        var zoneBlocks = blocks
            .Where(b => string.Equals(b.Zone, normalizedZone, StringComparison.OrdinalIgnoreCase))
            .OrderBy(static b => b.Order)
            .ToList();

        var orderIndex = 0;
        var visited = new HashSet<Guid>();
        foreach (var id in command.OrderedBlockIds)
        {
            var match = zoneBlocks.FirstOrDefault(b => b.Id.Value == id);
            if (match is not null && visited.Add(id))
            {
                match.SetOrder(orderIndex++);
            }
        }

        foreach (var remaining in zoneBlocks.Where(b => !visited.Contains(b.Id.Value)))
        {
            remaining.SetOrder(orderIndex++);
        }

        _ = await db.SaveChangesAsync(cancellationToken);

        var typeIds = zoneBlocks.Select(static b => b.BlockTypeId).Distinct().ToList();
        var types = await db
            .BlockTypes.AsNoTracking()
            .Where(t => typeIds.Contains(t.Id))
            .ToDictionaryAsync(static t => t.Id, cancellationToken);

        IReadOnlyList<CmsBlockResponse> result =
        [
            .. zoneBlocks
                .Where(b => types.ContainsKey(b.BlockTypeId))
                .OrderBy(static b => b.Order)
                .Select(b => CmsProjectionMapper.ToResponse(b, types[b.BlockTypeId])),
        ];
        return Result.Success(result);
    }
}
