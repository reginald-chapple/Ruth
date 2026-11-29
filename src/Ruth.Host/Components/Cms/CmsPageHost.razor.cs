using Microsoft.AspNetCore.Components;
using Ruth.Host.Middleware;
using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.SharedKernel.Messaging;

namespace Ruth.Host.Components.Cms;

/// <summary>Public and preview CMS host resolving Site -> Theme -> Layout -> Page -> Zone -> Block.</summary>
public sealed partial class CmsPageHost : ComponentBase
{
    private ResolvedCmsPageResponse? _resolved;
    private string? _errorMessage;
    private string _routeBasePrefix = string.Empty;
    private bool _isPreviewMode;
    private bool _isEmbeddedPreview;

    /// <summary>Gets or sets the optional site slug.</summary>
    [Parameter]
    public string? SiteSlug { get; set; }

    /// <summary>Gets or sets the catch-all CMS route path.</summary>
    [Parameter]
    public string? CmsPath { get; set; }

    [Inject]
    private IQueryDispatcher QueryDispatcher { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    protected override async Task OnParametersSetAsync()
    {
        var uri = new Uri(Navigation.Uri);
        var absolutePath = uri.AbsolutePath;
        _isPreviewMode = absolutePath.StartsWith(
            "/cms/preview/",
            StringComparison.OrdinalIgnoreCase
        );
        _isEmbeddedPreview = uri.Query.Contains("embed=1", StringComparison.OrdinalIgnoreCase);
        _routeBasePrefix = ResolveRouteBasePrefix(absolutePath, SiteSlug);

        var res = await QueryDispatcher.QueryAsync<ResolveCmsPageQuery, ResolvedCmsPageResponse>(
            new ResolveCmsPageQuery(
                Host: uri.Host,
                SiteSlug: SiteSlug,
                Path: CmsPath,
                IncludeUnpublished: _isPreviewMode
            )
        );

        if (res.IsSuccess)
        {
            _resolved = res.Value;
            _errorMessage = null;
        }
        else
        {
            _resolved = null;
            _errorMessage = res.PrimaryError.Description;
        }
    }

    private string ResolveNotFoundTitle()
    {
        var brand = Services.GetService<TenantWorkspaceBrandingState>()?.BrandTitle
            ?? "Organization Workspace";
        return $"Page Not Found — {brand}";
    }

    private static string ResolveRouteBasePrefix(string absolutePath, string? siteSlug)
    {
        return !string.IsNullOrWhiteSpace(siteSlug)
            && absolutePath.StartsWith("/cms/preview/", StringComparison.OrdinalIgnoreCase)
                ? $"/cms/preview/{siteSlug.Trim()}"
            : !string.IsNullOrWhiteSpace(siteSlug)
            && absolutePath.StartsWith("/site/", StringComparison.OrdinalIgnoreCase)
                ? $"/site/{siteSlug.Trim()}"
            : absolutePath.StartsWith("/cms/site", StringComparison.OrdinalIgnoreCase) ? "/cms/site"
            : string.Empty;
    }
}
