using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Infrastructure.HybridCache.Factories;

/// <summary>
/// Creates the <see cref="ContentCacheNode"/> stored in the published cache for a document or media item.
/// </summary>
internal interface ICacheNodeFactory
{
    /// <summary>
    /// Creates the cache node for the draft or published version of a document.
    /// </summary>
    /// <param name="content">The document.</param>
    /// <param name="preview"><c>true</c> to create the node for the draft version; <c>false</c> for the published version.</param>
    /// <returns>The cache node, holding only the values and cultures of the requested version.</returns>
    ContentCacheNode ToContentCacheNode(IContent content, bool preview);

    /// <summary>
    /// Creates the cache node for a media item.
    /// </summary>
    /// <param name="media">The media item.</param>
    /// <returns>The cache node.</returns>
    ContentCacheNode ToContentCacheNode(IMedia media);

    ContentCacheNode ToContentCacheNode(IElement element, bool preview);
}
