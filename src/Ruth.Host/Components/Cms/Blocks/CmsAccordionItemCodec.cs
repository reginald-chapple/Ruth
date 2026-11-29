using System.Globalization;
using System.Text.Json;

namespace Ruth.Host.Components.Cms.Blocks;

/// <summary>Serializes and reads dynamic accordion items from Block.Settings["ItemsJson"] with legacy Q1/A1 fallback.</summary>
public static class CmsAccordionItemCodec
{
    public const string ItemsJsonKey = "ItemsJson";

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    public static IList<CmsAccordionItem> ReadItems(IReadOnlyDictionary<string, string?> settings)
    {
        if (
            settings.TryGetValue(ItemsJsonKey, out var rawJson)
            && !string.IsNullOrWhiteSpace(rawJson)
        )
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<List<CmsAccordionItem>>(
                    rawJson,
                    _jsonOptions
                );
                if (parsed is not null)
                {
                    return parsed;
                }
            }
            catch (JsonException)
            {
                // Fall back to legacy numbered keys if malformed.
            }
        }

        return ReadLegacyFaqItems(settings);
    }

    public static string SerializeItems(IReadOnlyList<CmsAccordionItem> items)
    {
        return JsonSerializer.Serialize(items, _jsonOptions);
    }

    public static IList<CmsAccordionItem> CreateStarterItems()
    {
        return
        [
            new()
            {
                Title = "First accordion item",
                Content = "Add details, schedules, guidelines, or answers here.",
            },
            new()
            {
                Title = "Second accordion item",
                Content = "Use the block inspector to add, reorder, or remove items anytime.",
            },
        ];
    }

    private static List<CmsAccordionItem> ReadLegacyFaqItems(
        IReadOnlyDictionary<string, string?> settings
    )
    {
        List<CmsAccordionItem> legacy = [];
        for (var i = 1; i <= 10; i++)
        {
            var idx = i.ToString(CultureInfo.InvariantCulture);
            var q = settings.TryGetValue($"Q{idx}", out var qVal) ? qVal : null;
            var a = settings.TryGetValue($"A{idx}", out var aVal) ? aVal : null;
            if (!string.IsNullOrWhiteSpace(q) && !string.IsNullOrWhiteSpace(a))
            {
                legacy.Add(new CmsAccordionItem { Title = q.Trim(), Content = a.Trim() });
            }
        }

        return legacy;
    }
}
