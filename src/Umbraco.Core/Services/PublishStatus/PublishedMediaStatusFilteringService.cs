using Umbraco.Cms.Core.Collections;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services.Navigation;

/// <summary>
/// Filters published media based on availability.
/// </summary>
/// <remarks>
/// Media has no publishing, so media is available when it exists - and, when it varies by culture, has a name in the
/// requested culture.
/// </remarks>
internal sealed class PublishedMediaStatusFilteringService : IPublishedMediaStatusFilteringService
{
    private readonly IPublishedMediaCache _publishedMediaCache;
    private readonly IMediaCacheService _mediaCacheService;
    private readonly IVariationContextAccessor _variationContextAccessor;

    /// <summary>
    /// Initializes a new instance of the <see cref="PublishedMediaStatusFilteringService"/> class.
    /// </summary>
    /// <param name="publishedMediaCache">The published media cache for retrieving media items.</param>
    /// <param name="mediaCacheService">The media cache service used to materialise candidate keys in batches.</param>
    /// <param name="variationContextAccessor">The variation context accessor, used for the culture when none is requested.</param>
    public PublishedMediaStatusFilteringService(
        IPublishedMediaCache publishedMediaCache,
        IMediaCacheService mediaCacheService,
        IVariationContextAccessor variationContextAccessor)
    {
        _publishedMediaCache = publishedMediaCache;
        _mediaCacheService = mediaCacheService;
        _variationContextAccessor = variationContextAccessor;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Materialised in growing chunks: an all-L0-hit chunk stays fully synchronous, while a cold set
    /// collapses its database access into batched reads. Returned lazily so consumers like
    /// .FirstOrDefault() / .Take(n) can short-circuit without materialising the full result. Callers
    /// that need to enumerate the result more than once should buffer it themselves (.ToList() / .ToArray()).
    /// </remarks>
    public IEnumerable<IPublishedContent> FilterAvailable(IEnumerable<Guid> candidateKeys, string? culture)
    {
        culture = ResolveCulture(culture);

        return ChunkedTieredResolver.Resolve<Guid, IPublishedContent>(
                candidateKeys,
                ResolveCachedItems,
                ResolvePersistedItems)
            .Where(content => IsAvailableInCulture(content, culture));
    }

    /// <inheritdoc />
    public bool IsAvailable(IPublishedContent media, string? culture)
        => IsAvailableInCulture(media, ResolveCulture(culture));

    private static bool IsAvailableInCulture(IPublishedContent media, string culture)
        => culture == Constants.System.InvariantCulture
           || media.ContentType.VariesByCulture() is false
           || media.Cultures.ContainsKey(culture);

    private string ResolveCulture(string? culture)
        => culture ?? _variationContextAccessor.VariationContext?.Culture ?? string.Empty;

    /// <inheritdoc />
    public IEnumerable<IPublishedContent> Unfiltered(IEnumerable<Guid> candidateKeys)
        => candidateKeys.Select(_publishedMediaCache.GetById).WhereNotNull();

    private void ResolveCachedItems(IReadOnlyCollection<Guid> batchKeys, IDictionary<Guid, IPublishedContent> results)
    {
        foreach (Guid key in batchKeys)
        {
            if (_mediaCacheService.TryGetCached(key, out IPublishedContent? content) && content is not null)
            {
                results[key] = content;
            }
        }
    }

    private void ResolvePersistedItems(IReadOnlyCollection<Guid> missedKeys, IDictionary<Guid, IPublishedContent> results)
    {
        foreach (IPublishedContent content in _mediaCacheService.GetByKeys(missedKeys))
        {
            results[content.Key] = content;
        }
    }
}
