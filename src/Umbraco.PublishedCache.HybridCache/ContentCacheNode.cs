using System.ComponentModel;
using Umbraco.Cms.Infrastructure.HybridCache.Serialization;

namespace Umbraco.Cms.Infrastructure.HybridCache;

/// <summary>
/// Represents the draft or published version of a document, media item or element, as stored in the published cache.
/// </summary>
// This is for cache performance reasons, see https://learn.microsoft.com/en-us/aspnet/core/performance/caching/hybrid?view=aspnetcore-9.0#reuse-objects
[ImmutableObject(true)]
public sealed class ContentCacheNode
{
    /// <summary>
    /// Gets or sets the identifier of the item.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the unique key of the item.
    /// </summary>
    public Guid Key { get; set; }

    /// <summary>
    /// Gets or sets the sort order of the item among its siblings.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Gets or sets the date the item was created.
    /// </summary>
    public DateTime CreateDate { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the user who created the item.
    /// </summary>
    public int CreatorId { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the item's content type.
    /// </summary>
    public int ContentTypeId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the node holds the draft version rather than the published version.
    /// </summary>
    public bool IsDraft { get; set; }

    /// <summary>
    /// Gets or sets the data specific to the cached version, such as its name, property values and culture variations.
    /// </summary>
    public ContentData? Data { get; set; }

    /// <summary>
    /// Gets or sets the type of entity the node was built for.
    /// </summary>
    /// <remarks>
    /// Documents, media and elements are cached under their keys in one HybridCache, so a reader checks this to
    /// tell whether an entry is one of its own. It is unset on nodes cached before it was recorded.
    /// </remarks>
    public ContentCacheDataSerializerEntityType EntityType { get; set; }

    /// <summary>
    /// Gets a value indicating whether the node is known to have been built for an entity type other than the given one.
    /// </summary>
    /// <param name="entityType">The entity type the reader caches.</param>
    /// <returns><c>true</c> when <see cref="EntityType"/> is set and differs from <paramref name="entityType"/>.</returns>
    internal bool IsOtherEntityType(ContentCacheDataSerializerEntityType entityType)
        => EntityType != default && EntityType != entityType;
}
