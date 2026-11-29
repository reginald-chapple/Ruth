using Microsoft.EntityFrameworkCore;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.Modules.Cms.Domain;
using Ruth.Modules.Cms.Domain.Engine;
using Ruth.Modules.Cms.Infrastructure;
using Ruth.SharedKernel.Messaging;
using Ruth.SharedKernel.Results;

namespace Ruth.Modules.Cms.Slices.Engine;

internal sealed class UpdateCmsSiteCommandHandler(CmsDbContext db)
    : ICommandHandler<UpdateCmsSiteCommand, CmsSiteResponse>
{
    public async Task<Result<CmsSiteResponse>> HandleAsync(
        UpdateCmsSiteCommand command,
        CancellationToken cancellationToken = default
    )
    {
        var site = await db
            .Sites.Include(static s => s.Domains)
            .FirstOrDefaultAsync(s => s.Id == new CmsSiteId(command.SiteId), cancellationToken);
        if (site is null)
        {
            return Result.Failure<CmsSiteResponse>(
                CmsErrors.NotFound("Site", command.SiteId.ToString("D"))
            );
        }

        CmsThemeId? themeId =
            command.ThemeId is { } tid && tid != Guid.Empty ? new CmsThemeId(tid) : null;
        if (themeId is { } resolvedThemeId)
        {
            var themeExists = await db
                .Themes.AsNoTracking()
                .AnyAsync(t => t.Id == resolvedThemeId, cancellationToken);
            if (!themeExists)
            {
                return Result.Failure<CmsSiteResponse>(
                    CmsErrors.NotFound("Theme", resolvedThemeId.ToString())
                );
            }
        }

        CmsPageId? defaultPageId =
            command.DefaultPageId is { } pid && pid != Guid.Empty ? new CmsPageId(pid) : null;
        var updateRes = site.UpdateDetails(
            command.Name,
            command.Description,
            themeId,
            defaultPageId,
            command.IsActive
        );
        if (updateRes.IsFailure)
        {
            return Result.Failure<CmsSiteResponse>(updateRes.PrimaryError);
        }

        if (command.Branding is not null)
        {
            if (command.Branding.ServeAtRoot)
            {
                await ClearOtherRootSitesAsync(site.Id, cancellationToken);
            }

            site.ApplyBranding(command.Branding);
        }

        _ = await db.SaveChangesAsync(cancellationToken);
        return Result.Success(CmsProjectionMapper.ToResponse(site));
    }

    private async Task ClearOtherRootSitesAsync(CmsSiteId keepSiteId, CancellationToken ct)
    {
        var otherSites = await db.Sites.Where(s => s.Id != keepSiteId).ToListAsync(ct);

        foreach (var other in otherSites)
        {
            if (SiteBrandingCodec.IsServedAtRoot(other.AttributeValues))
            {
                other.SetAttributeValue(SiteBrandingCodec.ServeAtRootKey, "false");
            }
        }
    }
}
