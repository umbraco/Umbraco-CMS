using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.HybridCache.NotificationHandlers;

/// <summary>
///     Removes a deleted language from the cached data of culture variant media.
/// </summary>
/// <remarks>
///     Unlike documents, media have no publish status to hide a culture whose language no longer exists, so the stored
///     cache data of culture variant media types is rebuilt on the server that deleted the language, and the memory cache
///     entries for those types are evicted on every server.
/// </remarks>
internal sealed class MediaLanguageDeletedNotificationHandler :
    INotificationAsyncHandler<LanguageDeletedNotification>,
    INotificationAsyncHandler<LanguageCacheRefresherNotification>
{
    private readonly IMediaCacheService _mediaCacheService;
    private readonly IMediaTypeService _mediaTypeService;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MediaLanguageDeletedNotificationHandler" /> class.
    /// </summary>
    /// <param name="mediaCacheService">The media cache service.</param>
    /// <param name="mediaTypeService">The media type service.</param>
    public MediaLanguageDeletedNotificationHandler(IMediaCacheService mediaCacheService, IMediaTypeService mediaTypeService)
    {
        _mediaCacheService = mediaCacheService;
        _mediaTypeService = mediaTypeService;
    }

    /// <inheritdoc />
    public async Task HandleAsync(LanguageDeletedNotification notification, CancellationToken cancellationToken)
    {
        var mediaTypeIds = GetCultureVariantMediaTypeIds();
        if (mediaTypeIds.Length == 0)
        {
            return;
        }

        _mediaCacheService.Rebuild(mediaTypeIds);

        // The cache refresher may have evicted the memory cache entries before the stored data was rebuilt.
        await _mediaCacheService.RebuildMemoryCacheByContentTypeAsync(mediaTypeIds);
    }

    /// <inheritdoc />
    public async Task HandleAsync(LanguageCacheRefresherNotification notification, CancellationToken cancellationToken)
    {
        if (notification.MessageObject is not LanguageCacheRefresher.JsonPayload[] payloads
            || payloads.Any(x => x.ChangeType == LanguageCacheRefresher.JsonPayload.LanguageChangeType.Remove) is false)
        {
            return;
        }

        var mediaTypeIds = GetCultureVariantMediaTypeIds();
        if (mediaTypeIds.Length > 0)
        {
            await _mediaCacheService.RebuildMemoryCacheByContentTypeAsync(mediaTypeIds);
        }
    }

    private int[] GetCultureVariantMediaTypeIds()
        => _mediaTypeService.GetAll().Where(x => x.VariesByCulture()).Select(x => x.Id).ToArray();
}
