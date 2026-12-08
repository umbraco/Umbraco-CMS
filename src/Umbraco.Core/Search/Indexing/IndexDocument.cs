namespace Umbraco.Cms.Core.Search.Indexing;

/// <summary>
/// Represents a persisted snapshot of a previously-indexed document, used for change detection so that only actual field changes trigger re-indexing.
/// </summary>
public class IndexDocument
{
    /// <summary>
    /// Gets the key of the content item this document represents.
    /// </summary>
    public required Guid Key { get; init; }

    /// <summary>
    /// Gets the fields that were indexed for this document.
    /// </summary>
    public required IndexField[] Fields { get; init; }

    /// <summary>
    /// Gets a value indicating whether this snapshot is for the published (as opposed to draft) version.
    /// </summary>
    public required bool Published { get; init; }

    /// <summary>
    /// Gets the update date of the content item that the fields were collected from.
    /// </summary>
    /// <remarks>
    /// A snapshot whose update date differs from the content item's is stale. <see cref="DateTime.UnixEpoch"/>, the
    /// default, marks a snapshot that is not stamped, which is always stale.
    /// </remarks>
    public DateTime ContentUpdateDate { get; init; } = DateTime.UnixEpoch;
}
