using Microsoft.EntityFrameworkCore;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.Modules.Cms.Domain;
using Ruth.Modules.Cms.Infrastructure;
using Ruth.SharedKernel.Messaging;
using Ruth.SharedKernel.Results;

namespace Ruth.Modules.Cms.Slices.Engine;

internal sealed class UpdateCmsPageCommandHandler(CmsDbContext db)
    : ICommandHandler<UpdateCmsPageCommand, CmsPageResponse>
{
    public async Task<Result<CmsPageResponse>> HandleAsync(
        UpdateCmsPageCommand command,
        CancellationToken cancellationToken = default
    )
    {
        var page = await db
            .Pages.Include(static p => p.Routes)
            .Include(static p => p.Contexts)
            .FirstOrDefaultAsync(p => p.Id == new CmsPageId(command.PageId), cancellationToken);
        if (page is null)
        {
            return Result.Failure<CmsPageResponse>(
                CmsErrors.NotFound("Page", command.PageId.ToString("D"))
            );
        }

        var layoutRes = await ValidateLayoutAsync(page.SiteId, command.LayoutId, cancellationToken);
        if (layoutRes.IsFailure)
        {
            return Result.Failure<CmsPageResponse>(layoutRes.PrimaryError);
        }

        var updateRes = page.UpdateDetails(
            command.InternalName,
            command.PageTitle,
            command.BrowserTitle,
            command.Description,
            layoutRes.Value,
            command.Order,
            command.DisplayInNavWhen,
            command.IsPublished
        );
        if (updateRes.IsFailure)
        {
            return Result.Failure<CmsPageResponse>(updateRes.PrimaryError);
        }

        var routeErr = ApplyPrimaryRouteIfProvided(page, command.PrimaryRoute);
        if (routeErr is not null)
        {
            return Result.Failure<CmsPageResponse>(routeErr);
        }

        _ = await db.SaveChangesAsync(cancellationToken);
        return Result.Success(CmsProjectionMapper.ToResponse(page));
    }

    private async Task<Result<CmsLayoutId?>> ValidateLayoutAsync(
        CmsSiteId siteId,
        Guid? rawLayoutId,
        CancellationToken ct
    )
    {
        if (rawLayoutId is not { } lid || lid == Guid.Empty)
        {
            return Result.Success<CmsLayoutId?>(value: null);
        }

        var layoutId = new CmsLayoutId(lid);
        var exists = await db
            .Layouts.AsNoTracking()
            .AnyAsync(l => l.Id == layoutId && l.SiteId == siteId, ct);
        return exists
            ? Result.Success<CmsLayoutId?>(layoutId)
            : Result.Failure<CmsLayoutId?>(CmsErrors.NotFound("Layout", layoutId.ToString()));
    }

    private DomainError? ApplyPrimaryRouteIfProvided(
        Domain.Engine.CmsPage page,
        string? primaryRoute
    )
    {
        if (primaryRoute is null)
        {
            return null;
        }

        var existingRoutes = page.Routes.ToList();
        var routeRes = page.ReplacePrimaryRoute(primaryRoute);
        if (routeRes.IsFailure)
        {
            return routeRes.PrimaryError;
        }

        if (existingRoutes.Count > 0)
        {
            db.PageRoutes.RemoveRange(existingRoutes);
        }

        _ = db.PageRoutes.Add(routeRes.Value);
        return null;
    }
}
