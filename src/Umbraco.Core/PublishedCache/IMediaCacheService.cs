using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Umbraco.Cms.Core.PublishedCache;

/// <summary>
/// Defines operations for the media cache service.
/// </summary>
/// <remarks>
/// This service provides access to published media content with caching support,
/// including operations for cache seeding, refreshing, and rebuilding.
/// </remarks>
public interface IMediaCacheService
{
    /// <summary>
    /// Gets a published media item by its unique key.
    /// </summary>
    /// <param name="key">The unique key of the media.</param>
    /// <returns>The published media content, or <c>null</c> if not found.</returns>
    Task<IPublishedContent?> GetByKeyAsync(Guid key);

    /// <summary>
    /// Gets a published media item by its integer identifier.
    /// </summary>
    /// <param name="id">The integer identifier of the media.</param>
    /// <returns>The published media content, or <c>null</c> if not found.</returns>
    Task<IPublishedContent?> GetByIdAsync(int id);

    /// <summary>
    /// Gets multiple published media items by their unique keys, fetching any not already cached
    /// from the database in a single batched query rather than one at a time.
    /// </summary>
    /// <param name="keys">The unique keys of the media to retrieve.</param>
    /// <returns>The published media items that exist, in the same order as <paramref name="keys"/> (missing items omitted).</returns>
    /// <remarks>
    /// Used to materialise sets of keys (e.g. children/descendants) without the per-item database
    /// round trip and scope of repeated <see cref="GetByKeyAsync"/> calls when the cache is cold.
    /// The default implementation falls back to per-key retrieval so existing implementations keep working.
    /// </remarks>
    // TODO (V19): Remove the default implementation and reference to it in the remarks.
    async Task<IReadOnlyList<IPublishedContent>> GetByKeysAsync(IReadOnlyCollection<Guid> keys)
    {
        var result = new List<IPublishedContent>(keys.Count);
        foreach (Guid key in keys)
        {
            IPublishedContent? content = await GetByKeyAsync(key);
            if (content is not null)
            {
                result.Add(content);
            }
        }

        return result;
    }

    /// <summary>
    /// Gets a published media item by its unique key, for synchronous callers.
    /// </summary>
    /// <param name="key">The unique key of the media.</param>
    /// <returns>The published media content, or <c>null</c> if not found.</returns>
    /// <remarks>
    /// Implementations should avoid blocking on <see cref="GetByKeyAsync"/>, and read synchronously from the
    /// backing stores that support it: a caller blocked on asynchronous work needs a second thread to complete it.
    /// A store with no synchronous read, for example a distributed cache, may still have to be waited on.
    /// The default implementation blocks on <see cref="GetByKeyAsync"/>.
    /// </remarks>
    // TODO (V20): Remove the default implementation and reference to it in the remarks.
    IPublishedContent? GetByKey(Guid key)
        => GetByKeyAsync(key).GetAwaiter().GetResult();

    /// <summary>
    /// Gets a published media item by its integer identifier, for synchronous callers.
    /// </summary>
    /// <param name="id">The integer identifier of the media.</param>
    /// <returns>The published media content, or <c>null</c> if not found.</returns>
    /// <remarks>See <see cref="GetByKey"/>. The default implementation blocks on <see cref="GetByIdAsync"/>.</remarks>
    // TODO (V20): Remove the default implementation and reference to it in the remarks.
    IPublishedContent? GetById(int id)
        => GetByIdAsync(id).GetAwaiter().GetResult();

    /// <summary>
    /// Gets multiple published media items by their unique keys, for synchronous callers.
    /// </summary>
    /// <param name="keys">The unique keys of the media to retrieve.</param>
    /// <returns>The published media items that exist, in the same order as <paramref name="keys"/> (missing items omitted).</returns>
    /// <remarks>See <see cref="GetByKey"/>. The default implementation blocks on <see cref="GetByKeysAsync"/>.</remarks>
    // TODO (V20): Remove the default implementation and reference to it in the remarks.
    IReadOnlyList<IPublishedContent> GetByKeys(IReadOnlyCollection<Guid> keys)
        => GetByKeysAsync(keys).GetAwaiter().GetResult();

    /// <summary>
    /// Attempts to retrieve a media item from the in-memory converted-content cache without
    /// touching the distributed cache or the database.
    /// </summary>
    /// <param name="key">The unique key of the media.</param>
    /// <param name="content">When this method returns, contains the cached published media if a hit was made; otherwise <c>null</c>.</param>
    /// <returns><c>true</c> if the media was served from the in-memory cache; <c>false</c> if a slower retrieval (HybridCache or database) is required.</returns>
    /// <remarks>
    /// Synchronous fast-path used by sync consumers (e.g. <c>IPublishedMediaCache.GetById(bool, Guid)</c>)
    /// to avoid setting up the async state machine on the dominant warm-cache case. On a miss
    /// the caller falls back to the existing async path. The default implementation always
    /// returns <c>false</c> so the caller takes the async path.
    /// </remarks>
    // TODO (V19): Remove the default implementation.
    bool TryGetCached(Guid key, out IPublishedContent? content)
    {
        content = null;
        return false;
    }

    /// <summary>
    /// Determines whether media with the specified identifier exists in the cache.
    /// </summary>
    /// <param name="id">The integer identifier of the media.</param>
    /// <returns><c>true</c> if media with the specified identifier exists; otherwise, <c>false</c>.</returns>
    Task<bool> HasContentByIdAsync(int id);

    /// <summary>
    /// Refreshes the cache entry for the specified media item.
    /// </summary>
    /// <param name="media">The media item to refresh in the cache.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task RefreshMediaAsync(IMedia media);

    /// <summary>
    /// Refreshes the cache for the specified media item without leaving the calling thread.
    /// </summary>
    /// <param name="media">The media item to refresh.</param>
    /// <remarks>
    /// Runs inside the transaction that persists the media, under the media tree lock; awaiting there would need a
    /// second thread-pool thread while the first is blocked on the lock.
    /// </remarks>
    // TODO (V20): Remove the default implementation once locks and notification publishing are asynchronous.
    void RefreshMedia(IMedia media)
        => RefreshMediaAsync(media).GetAwaiter().GetResult();

    /// <summary>
    /// Rebuilds the memory cache for media items of the specified media types.
    /// </summary>
    /// <param name="mediaTypeIds">The collection of media type identifiers to rebuild in memory cache.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task RebuildMemoryCacheByContentTypeAsync(IEnumerable<int> mediaTypeIds);

    /// <summary>
    /// Clears all entries from the memory cache.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task ClearMemoryCacheAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Refreshes the memory cache entry for the media item with the specified key.
    /// </summary>
    /// <param name="key">The unique key of the media to refresh.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task RefreshMemoryCacheAsync(Guid key);

    /// <summary>
    /// Removes the media item with the specified key from the memory cache.
    /// </summary>
    /// <param name="key">The unique key of the media to remove.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task RemoveFromMemoryCacheAsync(Guid key);

    /// <summary>
    /// Removes the specified media item from the cache.
    /// </summary>
    /// <param name="media">The media item to remove from the cache.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task DeleteItemAsync(IContentBase media);

    /// <summary>
    /// Seeds the cache with initial media data.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task SeedAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Rebuilds the cache for media items of the specified media types.
    /// </summary>
    /// <param name="contentTypeIds">The collection of media type identifiers to rebuild.</param>
    void Rebuild(IReadOnlyCollection<int> contentTypeIds);

    /// <summary>
    /// Gets all published media items of the specified content type.
    /// </summary>
    /// <param name="contentType">The published content type to filter by.</param>
    /// <returns>A collection of published media items of the specified type.</returns>
    /// <remarks>
    ///     Items are read from the database on every call rather than from the cache. To get media of a type from the
    ///     cache, for example in front-end code, find the keys with
    ///     <see cref="Umbraco.Cms.Core.Services.Navigation.IMediaNavigationQueryService" /> and get the items from
    ///     <see cref="IPublishedMediaCache" />.
    /// </remarks>
    IEnumerable<IPublishedContent> GetByContentType(IPublishedContentType contentType);

    /// <summary>
    /// Clears all converted IPublishedContent entries from the in-memory cache,
    /// without rebuilding the underlying database cache or HybridCache entries.
    /// </summary>
    /// <remarks>
    /// Use this when the published model factory is reset (e.g. InMemoryAuto mode), which
    /// invalidates all compiled model types and makes cached instances of any type stale.
    /// </remarks>
    // TODO (V18): Remove default implementation.
    void ClearConvertedContentCache() { }

    /// <summary>
    /// Clears converted IPublishedContent entries for the specified media types from the in-memory cache,
    /// without rebuilding the underlying database cache or HybridCache entries.
    /// </summary>
    /// <remarks>
    /// Use this when the published model factory is NOT reset (e.g. SourceCodeAuto/SourceCodeManual modes),
    /// so only the affected media types need their converted cache cleared.
    /// </remarks>
    /// <param name="mediaTypeIds">The IDs of the media types whose converted entries should be cleared.</param>
    // TODO (V18): Remove default implementation.
    void ClearConvertedContentCache(IReadOnlyCollection<int> mediaTypeIds) { }
}
