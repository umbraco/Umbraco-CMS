using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;

namespace Umbraco.Cms.Infrastructure.HybridCache;

/// <summary>
/// Represents a document, media item or member in the published cache, holding the data of its draft version, its
/// published version, or both.
/// </summary>
internal sealed class ContentNode
{
    // everything that is common to both draft and published versions
    // keep this as small as possible
#pragma warning disable IDE1006 // Naming Styles

    /// <summary>
    /// The identifier of the item.
    /// </summary>
    public readonly int Id;


    // draft and published version (either can be null, but not both)
    // are models not direct PublishedContent instances
    private ContentData? _draftData;
    private ContentData? _publishedData;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentNode"/> class.
    /// </summary>
    /// <param name="id">The identifier of the item.</param>
    /// <param name="key">The unique key of the item.</param>
    /// <param name="sortOrder">The sort order of the item among its siblings.</param>
    /// <param name="createDate">The date the item was created.</param>
    /// <param name="creatorId">The identifier of the user who created the item.</param>
    /// <param name="contentType">The published content type of the item.</param>
    /// <param name="draftData">The data of the draft version, if any.</param>
    /// <param name="publishedData">The data of the published version, if any.</param>
    /// <exception cref="ArgumentException">Both <paramref name="draftData"/> and <paramref name="publishedData"/> are <c>null</c>.</exception>
    public ContentNode(
        int id,
        Guid key,
        int sortOrder,
        DateTime createDate,
        int creatorId,
        IPublishedContentType contentType,
        ContentData? draftData,
        ContentData? publishedData,
        int? owningContentId = null)
    {
        Id = id;
        Key = key;
        SortOrder = sortOrder;
        CreateDate = createDate;
        CreatorId = creatorId;
        ContentType = contentType;
        OwningContentId = owningContentId;

        if (draftData == null && publishedData == null)
        {
            throw new ArgumentException("Both draftData and publishedData cannot be null at the same time.");
        }

        _draftData = draftData;
        _publishedData = publishedData;
    }

    /// <summary>
    /// Gets a value indicating whether the node holds the data of a published version.
    /// </summary>
    public bool HasPublished => _publishedData != null;

    /// <summary>
    /// Gets the data of the draft version, or <c>null</c> when the node holds only the published version.
    /// </summary>
    public ContentData? DraftModel => _draftData;

    /// <summary>
    /// Gets the data of the published version, or <c>null</c> when the node holds only the draft version.
    /// </summary>
    public ContentData? PublishedModel => _publishedData;

    /// <summary>
    /// The unique key of the item.
    /// </summary>
    public readonly Guid Key;

    /// <summary>
    /// The published content type of the item.
    /// </summary>
    public IPublishedContentType ContentType;

    /// <summary>
    /// The sort order of the item among its siblings.
    /// </summary>
    public readonly int SortOrder;

    /// <summary>
    /// The date the item was created.
    /// </summary>
    public readonly DateTime CreateDate;

    /// <summary>
    /// The identifier of the user who created the item.
    /// </summary>
    public readonly int CreatorId;
    public readonly int? OwningContentId;

    /// <summary>
    /// Gets a value indicating whether the node holds a published version that is published in the given culture.
    /// </summary>
    /// <param name="culture">The culture code, matched regardless of case.</param>
    /// <returns><c>true</c> when the published version has a variation for <paramref name="culture"/>; otherwise <c>false</c>.</returns>
    public bool HasPublishedCulture(string culture) => _publishedData != null && (_publishedData.CultureInfos?.ContainsKey(culture) ?? false);
#pragma warning restore IDE1006 // Naming Styles
}
