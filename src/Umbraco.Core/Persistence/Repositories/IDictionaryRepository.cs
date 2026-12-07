using Umbraco.Cms.Core.Models;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Persistence.Repositories;

/// <summary>
///     Represents a repository for <see cref="IDictionaryItem" /> entities.
/// </summary>
public interface IDictionaryRepository : IReadWriteQueryRepository<int, IDictionaryItem>
{
    /// <summary>
    ///     Gets a dictionary item by its unique identifier.
    /// </summary>
    /// <param name="uniqueId">The unique identifier of the dictionary item.</param>
    /// <returns>The dictionary item if found; otherwise, <c>null</c>.</returns>
    IDictionaryItem? Get(Guid uniqueId);

    /// <summary>
    ///     Gets a dictionary item by its node identifier.
    /// </summary>
    /// <param name="nodeId">The node identifier of the dictionary item.</param>
    /// <returns>The dictionary item if found; otherwise, <c>null</c>.</returns>
    // TODO (V21): Remove the default implementation.
    IDictionaryItem? GetByNodeId(int nodeId) => null;

    /// <summary>
    ///     Gets the dictionary items whose parent is the specified dictionary item.
    /// </summary>
    /// <param name="parentKey">
    ///     The key of the parent dictionary item, or <c>null</c> for the items that have no parent dictionary item,
    ///     including the items located in a dictionary item container.
    /// </param>
    /// <returns>A collection of dictionary items.</returns>
    // TODO (V21): Remove the default implementation.
    IEnumerable<IDictionaryItem> GetChildren(Guid? parentKey)
#pragma warning disable CS0618 // Type or member is obsolete
        => GetMany(Array.Empty<int>()).Where(x => x.ParentId == parentKey);
#pragma warning restore CS0618 // Type or member is obsolete

    /// <summary>
    ///     Counts the dictionary items whose parent is the specified dictionary item.
    /// </summary>
    /// <param name="parentKey">
    ///     The key of the parent dictionary item, or <c>null</c> for the items that have no parent dictionary item,
    ///     including the items located in a dictionary item container.
    /// </param>
    /// <returns>The number of dictionary items.</returns>
    // TODO (V21): Remove the default implementation.
    int CountChildren(Guid? parentKey) => GetChildren(parentKey).Count();

    /// <summary>
    ///     Gets the translations of the dictionary items for a language, by dictionary item key.
    /// </summary>
    /// <param name="isoCode">The ISO code of the language.</param>
    /// <returns>
    ///     The translations by case-insensitive dictionary item key. Dictionary items without a translation for the
    ///     language are not included.
    /// </returns>
    // TODO (V21): Remove the default implementation.
    IReadOnlyDictionary<string, string> GetTranslations(string isoCode)
        => GetMany(Array.Empty<int>()).ToTranslations(isoCode);

    /// <summary>
    ///     Gets multiple dictionary items by their unique identifiers.
    /// </summary>
    /// <param name="uniqueIds">The unique identifiers of the dictionary items.</param>
    /// <returns>A collection of dictionary items.</returns>
    IEnumerable<IDictionaryItem> GetMany(params Guid[] uniqueIds) => Array.Empty<IDictionaryItem>();

    /// <summary>
    ///     Gets multiple dictionary items by their keys.
    /// </summary>
    /// <param name="keys">The keys of the dictionary items.</param>
    /// <returns>A collection of dictionary items.</returns>
    IEnumerable<IDictionaryItem> GetManyByKeys(params string[] keys) => Array.Empty<IDictionaryItem>();

    /// <summary>
    ///     Gets a dictionary item by its key.
    /// </summary>
    /// <param name="key">The key of the dictionary item.</param>
    /// <returns>The dictionary item if found; otherwise, <c>null</c>.</returns>
    IDictionaryItem? Get(string key);

    /// <summary>
    ///     Gets all descendant dictionary items of a parent item.
    /// </summary>
    /// <param name="parentId">The unique identifier of the parent item, or <c>null</c> for root items.</param>
    /// <param name="filter">An optional filter to apply to the results.</param>
    /// <returns>A collection of descendant dictionary items.</returns>
    IEnumerable<IDictionaryItem> GetDictionaryItemDescendants(Guid? parentId, string? filter = null);

    /// <summary>
    ///     Gets a mapping of dictionary item keys to their unique identifiers.
    /// </summary>
    /// <returns>A dictionary mapping keys to unique identifiers.</returns>
    Dictionary<string, Guid> GetDictionaryItemKeyMap();
}
