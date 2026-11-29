using Microsoft.EntityFrameworkCore;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.Modules.Cms.Domain;
using Ruth.Modules.Cms.Domain.Engine;
using Ruth.Modules.Cms.Infrastructure;
using Ruth.SharedKernel.Messaging;
using Ruth.SharedKernel.Results;

namespace Ruth.Modules.Cms.Slices.Engine;

internal sealed class CloneCmsThemeCommandHandler(CmsDbContext db)
    : ICommandHandler<CloneCmsThemeCommand, CmsThemeResponse>
{
    public async Task<Result<CmsThemeResponse>> HandleAsync(
        CloneCmsThemeCommand command,
        CancellationToken cancellationToken = default
    )
    {
        var (tokens, customCss, defaultDesc, error) = await ResolveSourceAsync(
            command,
            cancellationToken
        );
        if (error is not null)
        {
            return Result.Failure<CmsThemeResponse>(error);
        }

        var normalizedSlug = CmsTextNormalizer.NormalizeSlug(command.Slug);
        var duplicate = await db
            .Themes.AsNoTracking()
            .AnyAsync(t => t.Slug == normalizedSlug, cancellationToken);
        if (duplicate)
        {
            return Result.Failure<CmsThemeResponse>(
                CmsErrors.Conflict("Theme.Duplicate", $"Theme '{normalizedSlug}' already exists.")
            );
        }

        var created = CmsTheme.Create(
            command.Name,
            normalizedSlug,
            string.IsNullOrWhiteSpace(command.Description) ? defaultDesc : command.Description,
            tokens,
            customCss,
            isActive: true,
            isSystem: false
        );
        if (created.IsFailure)
        {
            return Result.Failure<CmsThemeResponse>(created.PrimaryError);
        }

        _ = db.Themes.Add(created.Value);
        _ = await db.SaveChangesAsync(cancellationToken);
        return Result.Success(CmsProjectionMapper.ToResponse(created.Value));
    }

    private async Task<(
        IReadOnlyDictionary<string, string>? Tokens,
        string? CustomCss,
        string? Description,
        DomainError? Error
    )> ResolveSourceAsync(CloneCmsThemeCommand command, CancellationToken ct)
    {
        if (command.SourceThemeId is { } sourceId && sourceId != Guid.Empty)
        {
            var existing = await db
                .Themes.AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == new CmsThemeId(sourceId), ct);
            return existing is null
                ? (null, null, null, CmsErrors.NotFound("Theme", sourceId.ToString("D")))
                : (existing.CssCustomProperties, existing.CustomCss, existing.Description, null);
        }

        var preset = CmsThemePresetCatalog.FindByKey(command.PresetKey)
            ?? CmsThemePresetCatalog.All[0];
        return (preset.CssCustomProperties, preset.CustomCss, preset.Description, null);
    }
}
