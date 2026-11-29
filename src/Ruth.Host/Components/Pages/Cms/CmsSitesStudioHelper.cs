using System.Globalization;
using Ruth.Host.Components.Cms;
using Ruth.Host.Components.Cms.Blocks;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.SharedKernel.Messaging;

namespace Ruth.Host.Components.Pages.Cms;

internal static class CmsSitesStudioHelper
{
    public static async Task<(bool Ok, string Message, string? QrSvg)> CreateShortLinkWithQrAsync(
        ICommandDispatcher commands,
        IQueryDispatcher queries,
        Guid siteId,
        string token,
        string targetUrl
    )
    {
        var res = await commands.SendAsync<CreatePageShortLinkCommand, PageShortLinkResponse>(
            new CreatePageShortLinkCommand(siteId, token, targetUrl)
        );
        if (res.IsFailure)
        {
            return (false, res.PrimaryError.Description, null);
        }

        var qrRes = await queries.QueryAsync<GetShortLinkQrQuery, ShortLinkQrResponse>(
            new GetShortLinkQrQuery(res.Value.Token)
        );
        return (
            true,
            $"Created shortlink /go/{res.Value.Token} with QR SVG.",
            qrRes.IsSuccess ? qrRes.Value.QrSvgMarkup : null
        );
    }

    public static async Task<(bool Ok, string Message, Guid? ThemeId)> CreateThemeAsync(
        ICommandDispatcher commands,
        string name,
        string slug,
        string accentColor
    )
    {
        var res = await commands.SendAsync<CreateCmsThemeCommand, CmsThemeResponse>(
            new CreateCmsThemeCommand(
                name,
                slug,
                CssCustomProperties: new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["--cms-accent"] = accentColor,
                }
            )
        );
        return res.IsSuccess
            ? (true, $"Created theme '{res.Value.Slug}'.", res.Value.Id)
            : (false, res.PrimaryError.Description, null);
    }

    public static async Task<(bool Ok, string Message)> PublishHtmlVersionAsync(
        ICommandDispatcher commands,
        Guid blockId,
        string markup
    )
    {
        var res = await commands.SendAsync<SaveHtmlContentVersionCommand, HtmlContentResponse>(
            new SaveHtmlContentVersionCommand(blockId, markup, AutoApprove: true)
        );
        return res.IsSuccess
            ? (
                true,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Published approved HTML v{res.Value.Version}."
                )
            )
            : (false, res.PrimaryError.Description);
    }

    public static async Task<(bool Ok, string Message, Guid? BlockId)> AddBlockWithDefaultsAsync(
        ICommandDispatcher commands,
        RuthBlockComponentRegistry blockRegistry,
        Guid pageId,
        string blockTypeKey,
        string zone,
        string name,
        int order
    )
    {
        var defaults = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (
            blockRegistry.TryGetDescriptor(blockTypeKey, out var desc)
            && desc?.SettingFields is not null
        )
        {
            foreach (var f in desc.SettingFields)
            {
                if (!string.IsNullOrEmpty(f.DefaultValue))
                {
                    defaults[f.Key] = f.DefaultValue;
                }
            }
        }

        if (
            string.Equals(blockTypeKey, "cms.accordion", StringComparison.OrdinalIgnoreCase)
            || string.Equals(blockTypeKey, "cms.faq-accordion", StringComparison.OrdinalIgnoreCase)
        )
        {
            defaults[CmsAccordionItemCodec.ItemsJsonKey] = CmsAccordionItemCodec.SerializeItems([
                .. CmsAccordionItemCodec.CreateStarterItems(),
            ]);
        }

        var res = await commands.SendAsync<CreateCmsBlockCommand, CmsBlockResponse>(
            new CreateCmsBlockCommand(
                blockTypeKey,
                zone,
                name,
                PageId: pageId,
                Order: order,
                Settings: defaults
            )
        );
        return res.IsSuccess
            ? (true, $"Added section '{res.Value.Name}' to zone '{res.Value.Zone}'.", res.Value.Id)
            : (false, res.PrimaryError.Description, null);
    }

    public static async Task<(bool Ok, string Message)> MoveBlockAsync(
        ICommandDispatcher commands,
        Guid pageId,
        IReadOnlyList<CmsBlockResponse> blocks,
        CmsBlockResponse block,
        int delta
    )
    {
        var zoneList = blocks
            .Where(b => string.Equals(b.Zone, block.Zone, StringComparison.OrdinalIgnoreCase))
            .OrderBy(static b => b.Order)
            .Select(static b => b.Id)
            .ToList();
        var currentIndex = zoneList.IndexOf(block.Id);
        var nextIndex = currentIndex + delta;
        if (currentIndex < 0 || nextIndex < 0 || nextIndex >= zoneList.Count)
        {
            return (true, string.Empty);
        }

        (zoneList[currentIndex], zoneList[nextIndex]) = (
            zoneList[nextIndex],
            zoneList[currentIndex]
        );
        var res = await commands.SendAsync<
            ReorderCmsBlocksCommand,
            IReadOnlyList<CmsBlockResponse>
        >(new ReorderCmsBlocksCommand(pageId, block.Zone, zoneList));
        return res.IsSuccess
            ? (true, "Reordered page sections.")
            : (false, res.PrimaryError.Description);
    }
}
