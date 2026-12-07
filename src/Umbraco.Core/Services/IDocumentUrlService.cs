using Umbraco.Cms.Core.Models;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Defines operations for handling document URLs.
/// </summary>
public interface IDocumentUrlService
{
    /// <summary>
    /// Gets a value indicating whether the service has been initialized.
    /// </summary>
    // TODO (V18): Remove the default implementation.
    bool IsInitialized => false;

    /// <summary>
    /// Initializes the service and ensure the content in the database is correct with the current configuration.
    /// </summary>
    /// <param name="forceEmpty">Forces an early return when we know there are no routes (i.e. on install).</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task InitAsync(bool forceEmpty, CancellationToken cancellationToken);

    /// <summary>
    /// Rebuilds all document URLs.
    /// </summary>
    Task RebuildAllUrlsAsync();

    /// <summary>
    /// Gets a single URL segment from a document key and culture. Preview urls are returned if isDraft is true.
    /// </summary>
    /// <param name="documentKey">The key of the document.</param>
    /// <param name="culture">The culture code.</param>
    /// <param name="isDraft">Whether to get the url of the draft or published document.</param>
    /// <returns>A URL segment for the document.</returns>
    /// <remarks>If more than one segment is available, the first retrieved and indicated as primary will be returned.</remarks>
    string? GetUrlSegment(Guid documentKey, string culture, bool isDraft);

    /// <summary>
    /// Gets the URL segments from a document key and culture. Preview urls are returned if isDraft is true.
    /// </summary>
    /// <param name="documentKey">The key of the document.</param>
    /// <param name="culture">The culture code.</param>
    /// <param name="isDraft">Whether to get the url of the draft or published document.</param>
    /// <returns>The URL segments for the document.</returns>
    IEnumerable<string> GetUrlSegments(Guid documentKey, string culture, bool isDraft)
        => throw new NotImplementedException();

    /// <summary>
    /// Creates or updates the URL segments for a single document.
    /// </summary>
    /// <param name="key">The document key.</param>
    Task CreateOrUpdateUrlSegmentsAsync(Guid key);

    /// <summary>
    /// Creates or updates the URL segments for a document and it's descendants.
    /// </summary>
    /// <param name="key">The document key.</param>
    Task CreateOrUpdateUrlSegmentsWithDescendantsAsync(Guid key);

    /// <summary>
    /// Creates or updates the URL segments for a collection of documents.
    /// </summary>
    /// <param name="documents">The document collection.</param>
    Task CreateOrUpdateUrlSegmentsAsync(IEnumerable<IContent> documents);

    /// <summary>
    /// Persists the URL segments of a document from the document itself, taking the locks that order the write against
    /// saves and against <see cref="RebuildAllUrlsAsync"/>.
    /// </summary>
    /// <param name="document">The document whose URL segments to persist.</param>
    /// <returns>A task that completes when the URL segments are persisted.</returns>
    // TODO (V20): Remove the default implementation.
    Task PersistUrlSegmentsAsync(IContent document)
        => PersistUrlSegmentsAsync(document, contentTreeWriteLockHeld: false);

    /// <summary>
    /// Persists the URL segments of a document from the document itself.
    /// </summary>
    /// <param name="document">The document whose URL segments to persist.</param>
    /// <param name="contentTreeWriteLockHeld">
    /// True only when the caller holds the content tree write lock, as the transaction that persists
    /// <paramref name="document"/> does; the write then needs no lock of its own. Any other caller passes false
    /// and the implementation takes the content tree read lock and the document URL write lock itself.
    /// </param>
    /// <remarks>
    /// The CMS calls this from the document repository's refresh notification, inside the transaction that persists
    /// <paramref name="document"/> and before the document's published flag reflects a publish or unpublish in
    /// progress, so implementations must read the published state from <see cref="IContent.PublishedState"/>.
    /// Implementations must work from <paramref name="document"/> itself: inside the content transaction the
    /// repository caches still hold the document as it was before the save, so loading it by key would persist the
    /// previous segments. Only the database is written; the in-memory cache is updated by the content cache
    /// refresher once the transaction has committed. The default implementation only keeps implementations written
    /// before this member compiling; it is not a correct implementation of the contract.
    /// </remarks>
    /// <returns>A task that completes when the URL segments are persisted.</returns>
    // TODO (V20): Remove the default implementation.
    Task PersistUrlSegmentsAsync(IContent document, bool contentTreeWriteLockHeld)
        => CreateOrUpdateUrlSegmentsAsync(document.Yield());

    /// <summary>
    /// Deletes all URLs from the cache for a collection of document keys.
    /// </summary>
    /// <param name="documentKeys">The collection of document keys.</param>
    Task DeleteUrlsFromCacheAsync(IEnumerable<Guid> documentKeys);

    /// <summary>
    /// Gets a document key by <see cref="Uri" />.
    /// </summary>
    /// <param name="uri">The uniform resource identifier.</param>
    /// <param name="isDraft">Whether to get the url of the draft or published document.</param>
    /// <returns>The document key, or null if not found.</returns>
    Guid? GetDocumentKeyByUri(Uri uri, bool isDraft) => throw new NotImplementedException(); // TODO (V19): Remove default implementation.

    /// <summary>
    /// Gets a document key by route.
    /// </summary>
    /// <param name="route">The route.</param>
    /// <param name="culture">The culture code.</param>
    /// <param name="documentStartNodeId">The document start node Id.</param>
    /// <param name="isDraft">Whether to get the url of the draft or published document.</param>
    /// <returns>The document key, or null if not found.</returns>
    Guid? GetDocumentKeyByRoute(string route, string? culture, int? documentStartNodeId, bool isDraft);

    /// <summary>
    /// Gets the legacy route format for a document key and culture.
    /// </summary>
    /// <param name="key">The key of the document.</param>
    /// <param name="culture">The culture code.</param>
    /// <param name="isDraft">Whether to get the url of the draft or published document.</param>
    /// <returns></returns>
    string GetLegacyRouteFormat(Guid key, string? culture, bool isDraft);

    /// <summary>
    /// Gets a value indicating whether any URLs have been cached.
    /// </summary>
    bool HasAny();

    /// <summary>
    /// Updates the in-memory URL segment cache for a single document without writing to the database.
    /// </summary>
    /// <param name="key">The document key.</param>
    // TODO (V19): Remove default implementation when external implementations have had time to adopt.
    Task UpdateUrlSegmentCacheAsync(Guid key)
        => CreateOrUpdateUrlSegmentsAsync(key);

    /// <summary>
    /// Updates the in-memory URL segment cache for a document and its descendants without writing to the database.
    /// </summary>
    /// <param name="key">The document key.</param>
    // TODO (V19): Remove default implementation when external implementations have had time to adopt.
    Task UpdateUrlSegmentCacheWithDescendantsAsync(Guid key)
        => CreateOrUpdateUrlSegmentsWithDescendantsAsync(key);
}
