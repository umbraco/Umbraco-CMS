namespace Umbraco.Cms.Core.Models.Entities;

/// <summary>
///     Represents a lightweight content entity, managed by the entity service.
/// </summary>
public interface IContentEntitySlim : IEntitySlim
{
    /// <summary>
    ///     Gets the content type alias.
    /// </summary>
    string ContentTypeAlias { get; }

    /// <summary>
    /// Gets the content type key.
    /// </summary>
    Guid ContentTypeKey { get; }

    /// <summary>
    /// Gets the listview key.
    /// </summary>
    Guid? ListViewKey { get; }

    /// <summary>
    ///     Gets the content type icon.
    /// </summary>
    string? ContentTypeIcon { get; }

    /// <summary>
    ///     Gets the content type thumbnail.
    /// </summary>
    string? ContentTypeThumbnail { get; }

    /// <summary>
    ///     Gets the content variation of the content type.
    /// </summary>
    ContentVariation Variations { get; }

    /// <summary>
    ///     Gets the variant name for each culture.
    /// </summary>
    /// <remarks>
    ///     Empty when the content type does not vary by culture.
    /// </remarks>
    IReadOnlyDictionary<string, string> CultureNames { get; }
}
