using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Umbraco.Cms.Core.PublishedCache;

/// <summary>
/// Defines operations for the document (content) cache service.
/// </summary>
/// <remarks>
/// This service provides access to published document content with caching support,
/// including operations for cache seeding, refreshing, and rebuilding.
/// </remarks>
public interface IDocumentCacheService : IContentCacheService
{
    /// <summary>
    /// Gets a published content item by its unique key.
    /// </summary>
    /// <param name="key">The unique key of the content.</param>
    /// <param name="preview">Optional value indicating whether to include unpublished content. If <c>null</c>, uses the default preview setting.</param>
    /// <returns>The published content, or <c>null</c> if not found.</returns>
    Task<IPublishedContent?> GetByKeyAsync(Guid key, bool? preview = null);

    /// <summary>
    /// Gets a published content item by its integer identifier.
    /// </summary>
    /// <param name="id">The integer identifier of the content.</param>
    /// <param name="preview">Optional value indicating whether to include unpublished content. If <c>null</c>, uses the default preview setting.</param>
    /// <returns>The published content, or <c>null</c> if not found.</returns>
    Task<IPublishedContent?> GetByIdAsync(int id, bool? preview = null);

    /// <summary>
    /// Gets multiple published content items by their unique keys, fetching any not already cached
    /// from the database in a single batched query rather than one at a time.
    /// </summary>
    /// <param name="keys">The unique keys of the content to retrieve.</param>
    /// <param name="preview">Optional value indicating whether to include unpublished content. If <c>null</c>, uses the default preview setting.</param>
    /// <returns>The published content items that exist, in the same order as <paramref name="keys"/> (missing items omitted).</returns>
    /// <remarks>
    /// Used to materialise sets of keys (e.g. children/descendants) without the per-item database
    /// round trip and scope of repeated <see cref="GetByKeyAsync"/> calls when the cache is cold.
    /// The default implementation falls back to per-key retrieval so existing implementations keep working.
    /// </remarks>
    // TODO (V19): Remove the default implementation and reference to it in the remarks.
    async Task<IReadOnlyList<IPublishedContent>> GetByKeysAsync(IReadOnlyCollection<Guid> keys, bool? preview = null)
    {
        var result = new List<IPublishedContent>(keys.Count);
        foreach (Guid key in keys)
        {
            IPublishedContent? content = await GetByKeyAsync(key, preview);
            if (content is not null)
            {
                result.Add(content);
            }
        }

        return result;
    }

    /// <summary>
    /// Gets a published content item by its unique key, for synchronous callers.
    /// </summary>
    /// <param name="key">The unique key of the content.</param>
    /// <param name="preview">Optional value indicating whether to include unpublished content. If <c>null</c>, uses the default preview setting.</param>
    /// <returns>The published content, or <c>null</c> if not found.</returns>
    /// <remarks>
    /// Implementations should avoid blocking on <see cref="GetByKeyAsync"/>, and read synchronously from the
    /// backing stores that support it: a caller blocked on asynchronous work needs a second thread to complete it.
    /// A store with no synchronous read, for example a distributed cache, may still have to be waited on.
    /// The default implementation blocks on <see cref="GetByKeyAsync"/>.
    /// </remarks>
    // TODO (V20): Remove the default implementation and reference to it in the remarks.
    IPublishedContent? GetByKey(Guid key, bool? preview = null)
        => GetByKeyAsync(key, preview).GetAwaiter().GetResult();

    /// <summary>
    /// Gets a published content item by its integer identifier, for synchronous callers.
    /// </summary>
    /// <param name="id">The integer identifier of the content.</param>
    /// <param name="preview">Optional value indicating whether to include unpublished content. If <c>null</c>, uses the default preview setting.</param>
    /// <returns>The published content, or <c>null</c> if not found.</returns>
    /// <remarks>See <see cref="GetByKey"/>. The default implementation blocks on <see cref="GetByIdAsync"/>.</remarks>
    // TODO (V20): Remove the default implementation and reference to it in the remarks.
    IPublishedContent? GetById(int id, bool? preview = null)
        => GetByIdAsync(id, preview).GetAwaiter().GetResult();

    /// <summary>
    /// Gets multiple published content items by their unique keys, for synchronous callers.
    /// </summary>
    /// <param name="keys">The unique keys of the content to retrieve.</param>
    /// <param name="preview">Optional value indicating whether to include unpublished content. If <c>null</c>, uses the default preview setting.</param>
    /// <returns>The published content items that exist, in the same order as <paramref name="keys"/> (missing items omitted).</returns>
    /// <remarks>See <see cref="GetByKey"/>. The default implementation blocks on <see cref="GetByKeysAsync"/>.</remarks>
    // TODO (V20): Remove the default implementation and reference to it in the remarks.
    IReadOnlyList<IPublishedContent> GetByKeys(IReadOnlyCollection<Guid> keys, bool? preview = null)
        => GetByKeysAsync(keys, preview).GetAwaiter().GetResult();

    /// <summary>
    /// Attempts to retrieve a content item from the in-memory converted-content cache without
    /// touching the distributed cache or the database.
    /// </summary>
    /// <param name="key">The unique key of the content.</param>
    /// <param name="preview">Whether to consider unpublished content.</param>
    /// <param name="content">When this method returns, contains the cached published content if a hit was made; otherwise <c>null</c>.</param>
    /// <returns><c>true</c> if the content was served from the in-memory cache; <c>false</c> if a slower retrieval (HybridCache or database) is required.</returns>
    /// <remarks>
    /// Synchronous fast-path used by sync consumers (e.g. <c>IPublishedContentCache.GetById(bool, Guid)</c>)
    /// to avoid setting up the async state machine on the dominant warm-cache case. On a miss
    /// the caller falls back to the existing async path. The default implementation always
    /// returns <c>false</c> so the caller takes the async path.
    /// </remarks>
    // TODO (V19): Remove the default implementation.
    bool TryGetCached(Guid key, bool preview, out IPublishedContent? content)
    {
        content = null;
        return false;
    }

    /// <summary>
    /// Determines whether content with the specified identifier exists in the cache.
    /// </summary>
    /// <param name="id">The integer identifier of the content.</param>
    /// <param name="preview">A value indicating whether to check for unpublished content.</param>
    /// <returns><c>true</c> if content with the specified identifier exists; otherwise, <c>false</c>.</returns>
    Task<bool> HasContentByIdAsync(int id, bool preview = false);

    /// <summary>
    /// Refreshes the cache entry for the specified content item.
    /// </summary>
    /// <param name="content">The content item to refresh in the cache.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task RefreshContentAsync(IContent content);

    /// <summary>
    /// Refreshes the cache for the specified content item without leaving the calling thread.
    /// </summary>
    /// <param name="content">The content item to refresh.</param>
    /// <remarks>
    /// Runs inside the transaction that persists the content, under the content tree lock. Until the lock wait and
    /// the notification pipeline are asynchronous, awaiting there needs a second thread-pool thread while the first
    /// is blocked, which under load stretches the time the lock is held. Implementations should avoid awaiting here
    /// wherever their backing store allows it.
    /// </remarks>
    // TODO (V20): Remove the default implementation once locks and notification publishing are asynchronous.
    void RefreshContent(IContent content)
        => RefreshContentAsync(content).GetAwaiter().GetResult();

    /// <summary>
    /// Gets all published content items of the specified content type.
    /// </summary>
    /// <param name="contentType">The published content type to filter by.</param>
    /// <returns>A collection of published content items of the specified type.</returns>
    /// <remarks>
    ///     <para>
    ///         Items are read from the database on every call rather than from the cache, and are returned whether or
    ///         not their ancestors are published.
    ///     </para>
    ///     <para>
    ///         To get published content of a type from the cache, for example in front-end code, find the keys with
    ///         <see cref="Umbraco.Cms.Core.Services.Navigation.IDocumentNavigationQueryService" /> and get the items from
    ///         <see cref="IPublishedContentCache" />.
    ///     </para>
    /// </remarks>
    IEnumerable<IPublishedContent> GetByContentType(IPublishedContentType contentType);
}
