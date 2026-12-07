using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Search.Indexing;

/// <summary>
/// Gathers the full set of index fields for a content item by running it through every registered <see cref="IContentIndexer"/>.
/// </summary>
public interface IContentIndexingDataCollectionService
{
    /// <summary>
    /// Collects the index fields for a content item, reusing a persisted <see cref="IndexDocument"/> snapshot when available.
    /// </summary>
    /// <param name="content">The content item to collect fields for.</param>
    /// <param name="published">Whether to collect fields for the published or draft version of the content.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The collected index fields, or null if the content has no cultures to index.</returns>
    [Obsolete("Please use the overload taking fromCache. Scheduled for removal in Umbraco 21.")]
    Task<IEnumerable<IndexField>?> CollectAsync(IContentBase content, bool published, CancellationToken cancellationToken);

    /// <summary>
    /// Collects the index fields for a content item, optionally ignoring any persisted <see cref="IndexDocument"/> snapshot.
    /// </summary>
    /// <param name="content">The content item to collect fields for.</param>
    /// <param name="published">Whether to collect fields for the published or draft version of the content.</param>
    /// <param name="fromCache">
    /// Whether to reuse a previously persisted snapshot when one is available. When false, any persisted snapshot is
    /// ignored and the fields are always collected from <paramref name="content"/>.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The collected index fields, or null if the content has no cultures to index.</returns>
    // TODO (V21): Remove the default implementation when the obsolete overload is removed.
    Task<IEnumerable<IndexField>?> CollectAsync(IContentBase content, bool published, bool fromCache, CancellationToken cancellationToken)
#pragma warning disable CS0618 // Type or member is obsolete
        => CollectAsync(content, published, cancellationToken);
#pragma warning restore CS0618 // Type or member is obsolete
}
