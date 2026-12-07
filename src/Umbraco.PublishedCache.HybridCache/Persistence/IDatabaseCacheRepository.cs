using Umbraco.Cms.Infrastructure.HybridCache.Serialization;

namespace Umbraco.Cms.Infrastructure.HybridCache.Persistence;

/// <summary>
/// Defines a repository for persisting content cache data.
/// </summary>
/// <remarks>
/// The source reads (<see cref="GetContentSource"/>, <see cref="GetContentSources"/>,
/// <see cref="GetContentSourceForPublishStates"/>, <see cref="GetMediaSource"/>, <see cref="GetMediaSources"/> and
/// their asynchronous counterparts) and <see cref="GetKeysOfEntityTypes"/> may be called without an ambient scope, as
/// they are on a cache miss. Inside a scope they read within its transaction, so they see what the scope has written.
/// The other members read and write through the ambient scope.
/// </remarks>
internal interface IDatabaseCacheRepository
{
    /// <summary>
    /// Deletes the specified content item from the cache database.
    /// </summary>
    Task DeleteContentItemAsync(int id);

    /// <summary>
    /// Gets a single cache node for a document key.
    /// </summary>
    /// <param name="key">The document key.</param>
    /// <param name="preview">A flag indicating whether to get the draft (preview) version or the published version.</param>
    Task<ContentCacheNode?> GetContentSourceAsync(Guid key, bool preview = false);

    /// <summary>
    /// Gets a single cache node for a document key, synchronously.
    /// </summary>
    /// <param name="key">The document key.</param>
    /// <param name="preview">A flag indicating whether to get the draft (preview) version or the published version.</param>
    ContentCacheNode? GetContentSource(Guid key, bool preview = false);

    /// <summary>
    /// Gets a collection of cache nodes for a collection of document keys, synchronously.
    /// </summary>
    /// <param name="keys">The document keys.</param>
    /// <param name="preview">A flag indicating whether to get the draft (preview) version or the published version.</param>
    IEnumerable<ContentCacheNode> GetContentSources(IEnumerable<Guid> keys, bool preview = false);

    /// <summary>
    /// Gets a single cache node for a media key, synchronously.
    /// </summary>
    /// <param name="key">The media key.</param>
    ContentCacheNode? GetMediaSource(Guid key);

    /// <summary>
    /// Gets a collection of cache nodes for a collection of media keys, synchronously.
    /// </summary>
    /// <param name="keys">The media keys.</param>
    IEnumerable<ContentCacheNode> GetMediaSources(IEnumerable<Guid> keys);

    /// <summary>
    /// Gets both draft and published cache nodes for a document key in a single query.
    /// </summary>
    /// <param name="key">The document key.</param>
    /// <returns>A tuple containing the draft and published cache nodes (either may be null).</returns>
    // TODO (V18): Remove the default implementation on this method.
    async Task<(ContentCacheNode? Draft, ContentCacheNode? Published)> GetContentSourceForPublishStatesAsync(Guid key)
    {
        ContentCacheNode? draftNode = await GetContentSourceAsync(key, preview: true);
        ContentCacheNode? publishedNode = await GetContentSourceAsync(key, preview: false);
        return (draftNode, publishedNode);
    }

    /// <summary>
    /// Gets a collection of cache nodes for a collection of document keys.
    /// </summary>
    /// <param name="keys">The document keys.</param>
    /// <param name="preview">A flag indicating whether to get the draft (preview) version or the published version.</param>
    // TODO (V18): Remove the default implementation on this method.
    async Task<IEnumerable<ContentCacheNode>> GetContentSourcesAsync(IEnumerable<Guid> keys, bool preview = false)
    {
        var contentCacheNodes = new List<ContentCacheNode>();
        foreach (Guid key in keys)
        {
            ContentCacheNode? contentSource = await GetContentSourceAsync(key, preview);
            if (contentSource is not null)
            {
                contentCacheNodes.Add(contentSource);
            }
        }

        return contentCacheNodes;
    }

    /// <summary>
    /// Gets a single cache node for a media key.
    /// </summary>
    Task<ContentCacheNode?> GetMediaSourceAsync(Guid key);

    /// <summary>
    /// Gets a collection of cache nodes for a collection of media keys.
    /// </summary>
    // TODO (V18): Remove the default implementation on this method.
    async Task<IEnumerable<ContentCacheNode>> GetMediaSourcesAsync(IEnumerable<Guid> keys)
    {
        var contentCacheNodes = new List<ContentCacheNode>();
        foreach (Guid key in keys)
        {
            ContentCacheNode? contentSource = await GetMediaSourceAsync(key);
            if (contentSource is not null)
            {
                contentCacheNodes.Add(contentSource);
            }
        }

        return contentCacheNodes;
    }

    /// <summary>
    /// Gets the published cache nodes for a collection of content type keys and entity type.
    /// </summary>
    /// <remarks>
    /// Documents that have never been published are excluded, and a document with unpublished changes is returned
    /// in its published state.
    /// </remarks>
    IEnumerable<ContentCacheNode> GetContentByContentTypeKey(IEnumerable<Guid> keys, ContentCacheDataSerializerEntityType entityType);

    /// <summary>
    /// Gets all content keys of specific document types.
    /// </summary>
    /// <param name="keys">The document types to find content using.</param>
    /// <param name="published">A flag indicating whether to restrict to just published content.</param>
    /// <returns>The keys of all content use specific document types.</returns>
    IEnumerable<Guid> GetDocumentKeysByContentTypeKeys(IEnumerable<Guid> keys, bool published = false);

    /// <summary>
    /// Gets content keys and their draft/published status for specific document types.
    /// </summary>
    /// <param name="contentTypeKeys">The document type keys to find content for.</param>
    /// <returns>Tuples of content key and whether the cache entry is a draft.</returns>
    // TODO (V18): Remove the default implementation on this method.
    IEnumerable<(Guid Key, bool IsDraft)> GetDocumentKeysWithPublishedStatus(IEnumerable<Guid> contentTypeKeys)
    {
        Guid[] keys = contentTypeKeys.ToArray();
        return GetDocumentKeysByContentTypeKeys(keys, published: false).Select(key => (key, true))
            .Concat(GetDocumentKeysByContentTypeKeys(keys, published: true).Select(key => (key, false)));
    }

    /// <summary>
    /// Gets all media content keys for specific media types.
    /// Uses a lightweight query that avoids loading serialized data.
    /// </summary>
    /// <param name="mediaTypeKeys">The media type keys to find media for.</param>
    /// <returns>The keys of all media items using the specified media types.</returns>
    // TODO (V18): Remove the default implementation on this method.
    IEnumerable<Guid> GetMediaKeysByContentTypeKeys(IEnumerable<Guid> mediaTypeKeys)
        => GetContentByContentTypeKey(mediaTypeKeys, ContentCacheDataSerializerEntityType.Media)
            .Select(x => x.Key);

    /// <summary>
    /// Refreshes the cache for the given document cache node.
    /// </summary>
    Task RefreshContentAsync(ContentCacheNode contentCacheNode);

    /// <summary>
    /// Refreshes the cache row for the given media cache node.
    /// </summary>
    Task RefreshMediaAsync(ContentCacheNode contentCacheNode);

    /// <summary>
    /// Removes the cache of published content for the given document.
    /// </summary>
    Task RemovePublishedContentAsync(int id);

    /// <summary>
    /// Deletes a content item's rows without leaving the calling thread.
    /// </summary>
    /// <remarks>
    /// The synchronous members run inside the content transaction, under the content tree lock. Until the lock wait
    /// and the notification pipeline are asynchronous, awaiting there needs a second thread-pool thread while the
    /// first is blocked, which under load stretches the time the lock is held.
    /// </remarks>
    /// <param name="id">The identifier of the content item.</param>
    // TODO (V20): Remove the default implementation once locks and notification publishing are asynchronous.
    void DeleteContentItem(int id) => DeleteContentItemAsync(id).GetAwaiter().GetResult();

    /// <summary>
    /// Refreshes a content item's rows without leaving the calling thread.
    /// </summary>
    /// <param name="contentCacheNode">The cache node to write.</param>
    // TODO (V20): Remove the default implementation once locks and notification publishing are asynchronous.
    void RefreshContent(ContentCacheNode contentCacheNode) => RefreshContentAsync(contentCacheNode).GetAwaiter().GetResult();

    /// <summary>
    /// Refreshes a media item's rows without leaving the calling thread.
    /// </summary>
    /// <param name="contentCacheNode">The cache node to write.</param>
    // TODO (V20): Remove the default implementation once locks and notification publishing are asynchronous.
    void RefreshMedia(ContentCacheNode contentCacheNode) => RefreshMediaAsync(contentCacheNode).GetAwaiter().GetResult();

    /// <summary>
    /// Removes a content item's published row without leaving the calling thread.
    /// </summary>
    /// <param name="id">The identifier of the content item.</param>
    // TODO (V20): Remove the default implementation once locks and notification publishing are asynchronous.
    void RemovePublishedContent(int id) => RemovePublishedContentAsync(id).GetAwaiter().GetResult();

    /// <summary>
    /// Gets the draft and published cache nodes of a document without leaving the calling thread.
    /// </summary>
    /// <param name="key">The key of the document.</param>
    /// <returns>The draft and published cache nodes; either is <c>null</c> when that state does not exist.</returns>
    // TODO (V20): Remove the default implementation once locks and notification publishing are asynchronous.
    (ContentCacheNode? Draft, ContentCacheNode? Published) GetContentSourceForPublishStates(Guid key)
        => GetContentSourceForPublishStatesAsync(key).GetAwaiter().GetResult();

    /// <summary>
    /// Gets the keys, from those given, that identify a document or media item of one of the given entity types.
    /// </summary>
    /// <remarks>
    /// Documents and media are cached under their keys in one HybridCache, so a cache checks this before
    /// caching <c>null</c> for a key, to avoid hiding an item of another entity type that reads the same cache key.
    /// </remarks>
    /// <param name="keys">The keys to check.</param>
    /// <param name="entityTypes">The entity types to match, combined as flags.</param>
    /// <returns>The keys that identify a node of one of the entity types.</returns>
    ISet<Guid> GetKeysOfEntityTypes(IReadOnlyCollection<Guid> keys, ContentCacheDataSerializerEntityType entityTypes);

    /// <summary>
    /// Rebuilds the caches for content and/or media based on the content type ids specified.
    /// </summary>
    /// <param name="contentTypeIds">
    ///     If not null will process content for the matching content types, if empty will process all
    ///     content.
    /// </param>
    /// <param name="mediaTypeIds">
    ///     If not null will process content for the matching media types, if empty will process all
    ///     media.
    /// </param>
    /// <param name="executeStep">
    ///     Optional delegate that wraps each discrete step (delete, page read + insert) in a scope.
    ///     When <c>null</c>, the caller is responsible for providing an ambient scope that covers the
    ///     entire operation. When provided, the repository invokes the delegate for each step, allowing
    ///     the caller to create and dispose a scope per step so that database locks are released between
    ///     pages — preventing long-running background rebuilds from blocking foreground content saves.
    /// </param>
    void Rebuild(
        IReadOnlyCollection<int>? contentTypeIds,
        IReadOnlyCollection<int>? mediaTypeIds,
        Action<Action>? executeStep);
}
