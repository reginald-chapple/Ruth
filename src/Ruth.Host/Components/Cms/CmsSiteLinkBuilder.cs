namespace Ruth.Host.Components.Cms;

/// <summary>Normalizes public CMS links across root-domain, /site/{slug}, and /cms/preview/{slug} modes.</summary>
public static class CmsSiteLinkBuilder
{
    private static readonly string[] _appOwnedPrefixes =
    [
        "/dashboard",
        "/login",
        "/logout",
        "/onboarding",
        "/admin",
        "/crm",
        "/groups",
        "/checkin",
        "/communication",
        "/finance",
        "/events/calendars",
        "/events/registrations",
        "/events/interactive",
        "/events/register",
        "/commerce",
        "/engagement",
        "/workflow",
        "/cms/",
        "/reporting",
        "/lms",
        "/search",
        "/security",
        "/give/campaigns",
        "/go/",
        "/api/",
    ];

    public static string ResolveHref(
        string? rawHref,
        string? routeBasePrefix,
        bool preserveEmbedQuery = false
    )
    {
        if (string.IsNullOrWhiteSpace(rawHref))
        {
            return AppendEmbed(
                string.IsNullOrEmpty(routeBasePrefix) ? "/" : $"{routeBasePrefix}/",
                preserveEmbedQuery
            );
        }

        var trimmed = rawHref.Trim();
        if (
            trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("tel:", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith('#')
        )
        {
            return trimmed;
        }

        if (!trimmed.StartsWith('/'))
        {
            trimmed = $"/{trimmed}";
        }

        if (string.IsNullOrEmpty(routeBasePrefix) || IsAppOwnedPath(trimmed))
        {
            return trimmed;
        }

        var combined = string.Equals(trimmed, "/", StringComparison.Ordinal)
            ? $"{routeBasePrefix}/"
            : $"{routeBasePrefix}{trimmed}";
        return AppendEmbed(combined, preserveEmbedQuery);
    }

    private static bool IsAppOwnedPath(string path)
    {
        foreach (var prefix in _appOwnedPrefixes)
        {
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string AppendEmbed(string url, bool preserveEmbed)
    {
        return !preserveEmbed || url.Contains("embed=1", StringComparison.OrdinalIgnoreCase) ? url
            : url.Contains('?', StringComparison.Ordinal) ? $"{url}&embed=1"
            : $"{url}?embed=1";
    }
}
