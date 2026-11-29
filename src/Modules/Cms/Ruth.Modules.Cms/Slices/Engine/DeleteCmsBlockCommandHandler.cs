using Microsoft.EntityFrameworkCore;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.Modules.Cms.Domain;
using Ruth.Modules.Cms.Infrastructure;
using Ruth.SharedKernel.Messaging;
using Ruth.SharedKernel.Results;

namespace Ruth.Modules.Cms.Slices.Engine;

internal sealed class DeleteCmsBlockCommandHandler(CmsDbContext db)
    : ICommandHandler<DeleteCmsBlockCommand>
{
    public async Task<Result> HandleAsync(
        DeleteCmsBlockCommand command,
        CancellationToken cancellationToken = default
    )
    {
        var blockId = new CmsBlockId(command.BlockId);
        var block = await db.Blocks.FirstOrDefaultAsync(b => b.Id == blockId, cancellationToken);
        if (block is null)
        {
            return Result.Failure(CmsErrors.NotFound("Block", command.BlockId.ToString("D")));
        }

        var htmlVersions = await db
            .HtmlContents.Where(h => h.BlockId == blockId)
            .ToListAsync(cancellationToken);
        if (htmlVersions.Count > 0)
        {
            db.HtmlContents.RemoveRange(htmlVersions);
        }

        _ = db.Blocks.Remove(block);
        _ = await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
