using Microsoft.EntityFrameworkCore;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.Modules.Cms.Domain;
using Ruth.Modules.Cms.Infrastructure;
using Ruth.SharedKernel.Messaging;
using Ruth.SharedKernel.Results;

namespace Ruth.Modules.Cms.Slices.Engine;

internal sealed class DeleteCmsPageCommandHandler(CmsDbContext db)
    : ICommandHandler<DeleteCmsPageCommand>
{
    public async Task<Result> HandleAsync(
        DeleteCmsPageCommand command,
        CancellationToken cancellationToken = default
    )
    {
        var pageId = new CmsPageId(command.PageId);
        var page = await db
            .Pages.Include(static p => p.Routes)
            .Include(static p => p.Contexts)
            .FirstOrDefaultAsync(p => p.Id == pageId, cancellationToken);
        if (page is null)
        {
            return Result.Failure(CmsErrors.NotFound("Page", command.PageId.ToString("D")));
        }

        var pageBlocks = await db
            .Blocks.Where(b => b.PageId == pageId)
            .ToListAsync(cancellationToken);
        var blockIds = pageBlocks.Select(static b => b.Id).ToList();
        if (blockIds.Count > 0)
        {
            var htmlVersions = await db
                .HtmlContents.Where(h => blockIds.Contains(h.BlockId))
                .ToListAsync(cancellationToken);
            if (htmlVersions.Count > 0)
            {
                db.HtmlContents.RemoveRange(htmlVersions);
            }

            db.Blocks.RemoveRange(pageBlocks);
        }

        _ = db.Pages.Remove(page);
        _ = await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
