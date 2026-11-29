using Ruth.Modules.Cms.Contracts.Engine;
using Ruth.Modules.Cms.Domain.Engine;
using Ruth.SharedKernel.Messaging;
using Ruth.SharedKernel.Results;

namespace Ruth.Modules.Cms.Slices.Engine;

internal sealed class GetCmsThemePresetsQueryHandler
    : IQueryHandler<GetCmsThemePresetsQuery, IReadOnlyList<CmsThemePresetDto>>
{
    public Task<Result<IReadOnlyList<CmsThemePresetDto>>> HandleAsync(
        GetCmsThemePresetsQuery query,
        CancellationToken cancellationToken = default
    )
    {
        return Task.FromResult(Result.Success(CmsThemePresetCatalog.All));
    }
}
