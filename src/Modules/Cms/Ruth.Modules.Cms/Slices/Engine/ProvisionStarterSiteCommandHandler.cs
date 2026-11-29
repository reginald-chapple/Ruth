using Microsoft.EntityFrameworkCore;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.Modules.Cms.Domain;
using Ruth.Modules.Cms.Domain.Engine;
using Ruth.Modules.Cms.Infrastructure;
using Ruth.SharedKernel.Messaging;
using Ruth.SharedKernel.Results;
using Ruth.SharedKernel.Time;

namespace Ruth.Modules.Cms.Slices.Engine;

internal sealed class ProvisionStarterSiteCommandHandler(CmsDbContext db, IClock clock)
    : ICommandHandler<ProvisionStarterSiteCommand, CmsSiteResponse>
{
    public async Task<Result<CmsSiteResponse>> HandleAsync(
        ProvisionStarterSiteCommand command,
        CancellationToken cancellationToken = default
    )
    {
        await CmsTenantSeedContributor.EnsureBuiltInBlockTypesAsync(db, cancellationToken);
        await CmsTenantSeedContributor.EnsureBuiltInThemesAsync(db, cancellationToken);

        var slug = CmsTextNormalizer.NormalizeSlug(command.Slug);
        if (string.IsNullOrWhiteSpace(slug))
        {
            return Result.Failure<CmsSiteResponse>(
                CmsErrors.Validation("Site.SlugInvalid", "Site slug is invalid.")
            );
        }

        if (await db.Sites.AsNoTracking().AnyAsync(s => s.Slug == slug, cancellationToken))
        {
            return Result.Failure<CmsSiteResponse>(
                CmsErrors.Conflict("Site.Duplicate", $"Site '{slug}' already exists.")
            );
        }

        var themeId = await ResolveThemeIdAsync(command, cancellationToken);
        var siteRes = CmsSite.Create(
            command.SiteName,
            slug,
            description: $"Public website for {command.SiteName.Trim()}",
            themeId: themeId
        );
        if (siteRes.IsFailure)
        {
            return Result.Failure<CmsSiteResponse>(siteRes.PrimaryError);
        }

        var site = siteRes.Value;
        var domainErr = ConfigureSiteDomainAndBranding(site, command);
        if (domainErr is not null)
        {
            return Result.Failure<CmsSiteResponse>(domainErr);
        }

        if (command.ServeAtRoot)
        {
            await ClearOtherRootSitesAsync(cancellationToken);
        }

        _ = db.Sites.Add(site);
        var layoutsBySlug = CreateLayouts(site);
        var blockTypesByKey = await db
            .BlockTypes.AsNoTracking()
            .ToDictionaryAsync(
                static b => b.Key,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken
            );
        CreatePagesAndBlocks(site, layoutsBySlug, blockTypesByKey);

        _ = await db.SaveChangesAsync(cancellationToken);
        return Result.Success(CmsProjectionMapper.ToResponse(site));
    }

    private static DomainError? ConfigureSiteDomainAndBranding(
        CmsSite site,
        ProvisionStarterSiteCommand command
    )
    {
        if (!string.IsNullOrWhiteSpace(command.PrimaryDomain))
        {
            var domRes = site.AddDomain(command.PrimaryDomain, isPrimary: true);
            if (domRes.IsFailure)
            {
                return domRes.PrimaryError;
            }
        }

        var branding = StarterSiteBlueprintBuilder.BuildDefaultBranding(
            site.Name,
            command.Tagline,
            command.FooterTaxNotice,
            command.ServeAtRoot
        );
        site.ApplyBranding(branding);
        return null;
    }

    private async Task<CmsThemeId?> ResolveThemeIdAsync(
        ProvisionStarterSiteCommand command,
        CancellationToken ct
    )
    {
        if (command.ThemeId is { } explicitId && explicitId != Guid.Empty)
        {
            var exists = await db
                .Themes.AsNoTracking()
                .AnyAsync(t => t.Id == new CmsThemeId(explicitId), ct);
            if (exists)
            {
                return new CmsThemeId(explicitId);
            }
        }

        var presetSlug = CmsTextNormalizer.NormalizeSlug(
            command.ThemePresetKey ?? CmsThemePresetCatalog.CivicModernKey
        );
        var match = await db
            .Themes.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Slug == presetSlug, ct);
        return match?.Id;
    }

    private Dictionary<string, CmsLayout> CreateLayouts(CmsSite site)
    {
        var map = new Dictionary<string, CmsLayout>(StringComparer.OrdinalIgnoreCase);
        foreach (var spec in StarterSiteBlueprintBuilder.BuildLayouts())
        {
            var res = CmsLayout.Create(
                site.Id,
                spec.Name,
                spec.Slug,
                spec.FileName,
                zones: spec.Zones
            );
            if (res.IsSuccess)
            {
                _ = db.Layouts.Add(res.Value);
                map[spec.Slug] = res.Value;
            }
        }

        return map;
    }

    private void CreatePagesAndBlocks(
        CmsSite site,
        Dictionary<string, CmsLayout> layoutsBySlug,
        Dictionary<string, CmsBlockType> blockTypesByKey
    )
    {
        var now = clock.UtcNow;
        foreach (var pageSpec in StarterSiteBlueprintBuilder.BuildPages(site.Name))
        {
            if (!layoutsBySlug.TryGetValue(pageSpec.LayoutSlug, out var layout))
            {
                continue;
            }

            var pageRes = CmsPage.Create(
                site.Id,
                layout.Id,
                pageSpec.InternalName,
                pageSpec.PageTitle,
                browserTitle: pageSpec.PageTitle,
                description: pageSpec.Description,
                order: pageSpec.Order,
                displayInNavWhen: PageNavDisplayMode.Always,
                outputCacheDurationSeconds: 60,
                isPublished: true
            );
            if (pageRes.IsFailure)
            {
                continue;
            }

            var page = pageRes.Value;
            _ = page.AddRoute(pageSpec.Route);
            _ = db.Pages.Add(page);

            if (pageSpec.IsDefault)
            {
                site.SetDefaultPage(page.Id);
            }

            AddStarterBlocks(page, pageSpec.Blocks, blockTypesByKey, now);
        }
    }

    private void AddStarterBlocks(
        CmsPage page,
        IReadOnlyList<StarterSiteBlueprintBuilder.BlockSpec> blockSpecs,
        Dictionary<string, CmsBlockType> blockTypesByKey,
        DateTimeOffset now
    )
    {
        var order = 0;
        foreach (var spec in blockSpecs)
        {
            if (!blockTypesByKey.TryGetValue(spec.BlockTypeKey, out var blockType))
            {
                continue;
            }

            var blockRes = CmsBlock.Create(
                blockType.Id,
                spec.Zone,
                spec.Name,
                pageId: page.Id,
                order: order++,
                settings: spec.Settings
            );
            if (blockRes.IsFailure)
            {
                continue;
            }

            _ = db.Blocks.Add(blockRes.Value);
            if (!string.IsNullOrWhiteSpace(spec.ApprovedHtml))
            {
                var htmlRes = HtmlContent.Create(blockRes.Value.Id, version: 1, spec.ApprovedHtml);
                if (htmlRes.IsSuccess)
                {
                    htmlRes.Value.SetApproval(isApproved: true, approvedByPersonId: null, now);
                    _ = db.HtmlContents.Add(htmlRes.Value);
                }
            }
        }
    }

    private async Task ClearOtherRootSitesAsync(CancellationToken ct)
    {
        var existingSites = await db.Sites.ToListAsync(ct);
        foreach (var other in existingSites)
        {
            if (SiteBrandingCodec.IsServedAtRoot(other.AttributeValues))
            {
                other.SetAttributeValue(SiteBrandingCodec.ServeAtRootKey, "false");
            }
        }
    }
}
