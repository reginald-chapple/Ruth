using Microsoft.Extensions.DependencyInjection;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.Modules.Cms.Tests.Fixtures;
using Ruth.SharedKernel.Messaging;
using Xunit;

namespace Ruth.Modules.Cms.Tests.Infrastructure;

[Collection(CmsFixtures.Name)]
public sealed class CmsThemeAndStarterSiteIntegrationTests(CmsContainersFixture containers)
{
    [Fact]
    public async Task ThemePresets_CloneUpdate_StarterSiteProvisioning_AndPageBlockCrud_WorkEndToEnd()
    {
        var dbConn = await containers.CreateIsolatedDatabaseAsync();
        await using var sp = await CmsTestHostFactory.CreateAsync(dbConn);
        await using var scope = sp.CreateAsyncScope();
        var commands = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
        var queries = scope.ServiceProvider.GetRequiredService<IQueryDispatcher>();

        var customTheme = await VerifyThemesAndCloneAsync(commands, queries);
        var site = await ProvisionAndVerifyStarterSiteAsync(commands, queries, customTheme.Id);
        await VerifyPageAndBlockMutationsAsync(commands, queries, site.Id);
    }

    private static async Task<CmsThemeResponse> VerifyThemesAndCloneAsync(
        ICommandDispatcher commands,
        IQueryDispatcher queries
    )
    {
        var themesRes = await queries.QueryAsync<
            GetCmsThemesQuery,
            IReadOnlyList<CmsThemeResponse>
        >(new GetCmsThemesQuery());
        Assert.True(themesRes.IsSuccess);
        Assert.True(themesRes.Value.Count >= 4);

        var clonedRes = await commands.SendAsync<CloneCmsThemeCommand, CmsThemeResponse>(
            new CloneCmsThemeCommand(
                Name: "Editorial Custom",
                Slug: "editorial-custom",
                PresetKey: "editorial-story"
            )
        );
        Assert.True(clonedRes.IsSuccess);

        var updatedTokens = new Dictionary<string, string>(
            clonedRes.Value.CssCustomProperties,
            StringComparer.Ordinal
        )
        {
            ["--cms-primary"] = "#1d4ed8",
        };
        var updatedRes = await commands.SendAsync<UpdateCmsThemeCommand, CmsThemeResponse>(
            new UpdateCmsThemeCommand(
                clonedRes.Value.Id,
                "Editorial Custom Blue",
                "Refined blue palette",
                updatedTokens,
                ".cms-hero { letter-spacing: -0.01em; }",
                IsActive: true
            )
        );
        Assert.True(updatedRes.IsSuccess);
        Assert.Contains(
            "--cms-primary: #1d4ed8;",
            updatedRes.Value.RenderedCssBundle,
            StringComparison.Ordinal
        );
        return updatedRes.Value;
    }

    private static async Task<CmsSiteResponse> ProvisionAndVerifyStarterSiteAsync(
        ICommandDispatcher commands,
        IQueryDispatcher queries,
        Guid themeId
    )
    {
        var siteRes = await commands.SendAsync<ProvisionStarterSiteCommand, CmsSiteResponse>(
            new ProvisionStarterSiteCommand(
                SiteName: "Hope Neighborhood Alliance",
                Slug: "hope-alliance",
                ThemeId: themeId,
                PrimaryDomain: "hope.example.org",
                ServeAtRoot: true
            )
        );
        Assert.True(siteRes.IsSuccess);
        Assert.NotNull(siteRes.Value.Branding);
        Assert.True(siteRes.Value.Branding.ServeAtRoot);

        var layouts = (
            await queries.QueryAsync<GetCmsLayoutsQuery, IReadOnlyList<CmsLayoutResponse>>(
                new GetCmsLayoutsQuery(siteRes.Value.Id)
            )
        ).Value;
        Assert.Equal(5, layouts.Count);

        var pages = (
            await queries.QueryAsync<GetCmsPagesQuery, IReadOnlyList<CmsPageResponse>>(
                new GetCmsPagesQuery(siteRes.Value.Id, IncludeUnpublished: true)
            )
        ).Value;
        Assert.Equal(6, pages.Count);

        var rootResolved = await queries.QueryAsync<ResolveCmsPageQuery, ResolvedCmsPageResponse>(
            new ResolveCmsPageQuery(
                Host: "localhost",
                Path: string.Empty,
                RequireRootOrDomainMatch: true
            )
        );
        Assert.True(rootResolved.IsSuccess);
        Assert.Equal("hope-alliance", rootResolved.Value.Site.Slug);
        Assert.NotNull(rootResolved.Value.NavigationItems);
        Assert.Equal(6, rootResolved.Value.NavigationItems.Count);
        Assert.True(rootResolved.Value.BlocksByZone.ContainsKey("Hero"));
        Assert.True(rootResolved.Value.BlocksByZone.ContainsKey("Main"));

        var aboutResolved = await queries.QueryAsync<ResolveCmsPageQuery, ResolvedCmsPageResponse>(
            new ResolveCmsPageQuery(
                Host: "hope.example.org",
                Path: "about",
                RequireRootOrDomainMatch: true
            )
        );
        Assert.True(aboutResolved.IsSuccess);
        Assert.Equal("About Us", aboutResolved.Value.Page.PageTitle);
        Assert.NotEmpty(aboutResolved.Value.ActiveHtmlByBlockId);
        return siteRes.Value;
    }

    private static async Task VerifyPageAndBlockMutationsAsync(
        ICommandDispatcher commands,
        IQueryDispatcher queries,
        Guid siteId
    )
    {
        var pages = (
            await queries.QueryAsync<GetCmsPagesQuery, IReadOnlyList<CmsPageResponse>>(
                new GetCmsPagesQuery(siteId, IncludeUnpublished: true)
            )
        ).Value;
        var homePage = pages.First(static p =>
            string.Equals(p.InternalName, "Home", StringComparison.Ordinal)
        );
        var blocks = (
            await queries.QueryAsync<GetCmsBlocksQuery, IReadOnlyList<CmsBlockResponse>>(
                new GetCmsBlocksQuery(PageId: homePage.Id)
            )
        ).Value;
        var mainBlocks = blocks
            .Where(static b => string.Equals(b.Zone, "Main", StringComparison.OrdinalIgnoreCase))
            .OrderBy(static b => b.Order)
            .ToList();
        Assert.True(mainBlocks.Count >= 2);

        var reversedIds = mainBlocks.Select(static b => b.Id).Reverse().ToList();
        var reordered = await commands.SendAsync<
            ReorderCmsBlocksCommand,
            IReadOnlyList<CmsBlockResponse>
        >(new ReorderCmsBlocksCommand(homePage.Id, "Main", reversedIds));
        Assert.True(reordered.IsSuccess);
        Assert.Equal(reversedIds[0], reordered.Value[0].Id);

        var delBlock = await commands.SendAsync(new DeleteCmsBlockCommand(reversedIds[^1]));
        Assert.True(delBlock.IsSuccess);

        var contactPage = pages.First(static p =>
            string.Equals(p.InternalName, "Contact", StringComparison.Ordinal)
        );
        var updPage = await commands.SendAsync<UpdateCmsPageCommand, CmsPageResponse>(
            new UpdateCmsPageCommand(
                contactPage.Id,
                "Contact Us",
                "Contact Our Team",
                Description: "Updated contact SEO",
                Order: contactPage.Order,
                IsPublished: true,
                PrimaryRoute: "reach-out"
            )
        );
        Assert.True(updPage.IsSuccess);
        Assert.Equal("reach-out", updPage.Value.Routes[0].Route);

        var delPage = await commands.SendAsync(new DeleteCmsPageCommand(contactPage.Id));
        Assert.True(delPage.IsSuccess);
    }
}
