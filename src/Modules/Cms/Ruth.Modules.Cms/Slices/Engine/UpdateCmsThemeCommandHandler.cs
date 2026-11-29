using Microsoft.EntityFrameworkCore;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.Modules.Cms.Domain;
using Ruth.Modules.Cms.Infrastructure;
using Ruth.SharedKernel.Messaging;
using Ruth.SharedKernel.Results;

namespace Ruth.Modules.Cms.Slices.Engine;

internal sealed class UpdateCmsThemeCommandHandler(CmsDbContext db)
    : ICommandHandler<UpdateCmsThemeCommand, CmsThemeResponse>
{
    public async Task<Result<CmsThemeResponse>> HandleAsync(
        UpdateCmsThemeCommand command,
        CancellationToken cancellationToken = default
    )
    {
        var theme = await db.Themes.FirstOrDefaultAsync(
            t => t.Id == new CmsThemeId(command.ThemeId),
            cancellationToken
        );
        if (theme is null)
        {
            return Result.Failure<CmsThemeResponse>(
                CmsErrors.NotFound("Theme", command.ThemeId.ToString("D"))
            );
        }

        var updateRes = theme.Update(
            command.Name,
            command.Description,
            command.CssCustomProperties,
            command.CustomCss,
            command.IsActive
        );
        if (updateRes.IsFailure)
        {
            return Result.Failure<CmsThemeResponse>(updateRes.PrimaryError);
        }

        _ = await db.SaveChangesAsync(cancellationToken);
        return Result.Success(CmsProjectionMapper.ToResponse(theme));
    }
}
