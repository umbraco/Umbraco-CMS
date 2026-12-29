using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Persistence.Repositories;

/// <summary>
///     Defines the base implementation of a repository for content items.
/// </summary>
public interface IContentRepository<in TId, TEntity> : IReadWriteQueryRepository<TId, TEntity>
    where TEntity : IUmbracoEntity
{
    /// <summary>
    ///     Gets the recycle bin identifier.
    /// </summary>
    int RecycleBinId { get; }

    /// <summary>
    ///     Updates the sort order of the specified nodes so that each node's sort order matches its
    ///     position in the supplied (already ordered) collection, in a single set-based update.
    /// </summary>
    /// <param name="orderedNodeIds">The node identifiers in their desired order.</param>
    /// <remarks>
    ///     This persists the sort order directly and does not load the entities or fire any notifications;
    ///     callers are responsible for any required cache refresh and auditing.
    /// </remarks>
    // TODO (V19): Remove the default implementation.
    void UpdateSortOrder(IReadOnlyList<int> orderedNodeIds)
        => throw new NotImplementedException();

    /// <summary>
    ///     Gets versions.
    /// </summary>
    /// <remarks>Current version is first, and then versions are ordered with most recent first.</remarks>
    IEnumerable<TEntity> GetAllVersions(int nodeId);

    /// <summary>
    ///     Gets versions.
    /// </summary>
    /// <remarks>Current version is first, and then versions are ordered with most recent first.</remarks>
    IEnumerable<TEntity> GetAllVersionsSlim(int nodeId, int skip, int take);

    /// <summary>
    ///     Gets version identifiers.
    /// </summary>
    /// <remarks>Current version is first, and then versions are ordered with most recent first.</remarks>
    IEnumerable<int> GetVersionIds(int id, int topRows);

    /// <summary>
    ///     Gets a version.
    /// </summary>
    TEntity? GetVersion(int versionId);

    /// <summary>
    ///     Deletes a version.
    /// </summary>
    void DeleteVersion(int versionId);

    /// <summary>
    ///     Deletes all versions older than a date.
    /// </summary>
    void DeleteVersions(int nodeId, DateTime versionDate);

    /// <summary>
    ///     Gets the recycle bin content.
    /// </summary>
    IEnumerable<TEntity> GetRecycleBin();

    /// <summary>
    ///     Gets the count of content items of a given content type.
    /// </summary>
    int Count(string? contentTypeAlias = null);

    /// <summary>
    ///     Gets the count of child content items of a given parent content, of a given content type.
    /// </summary>
    int CountChildren(int parentId, string? contentTypeAlias = null);

    /// <summary>
    ///     Gets the count of descendant content items of a given parent content, of a given content type.
    /// </summary>
    int CountDescendants(int parentId, string? contentTypeAlias = null);

    /// <summary>
    ///     Gets paged content items.
    /// </summary>
    /// <remarks>Here, <paramref name="filter" /> can be null but <paramref name="ordering" /> cannot.</remarks>
    [Obsolete("Please use the method overload with all parameters. Scheduled for removal in Umbraco 19.")]
    IEnumerable<TEntity> GetPage(
        IQuery<TEntity>? query,
        long pageIndex,
        int pageSize,
        out long totalRecords,
        IQuery<TEntity>? filter,
        Ordering? ordering);

    /// <summary>
    ///     Gets paged content items.
    /// </summary>
    /// <param name="query">The base query for content items.</param>
    /// <param name="pageIndex">The page index (zero-based).</param>
    /// <param name="pageSize">The number of items per page.</param>
    /// <param name="totalRecords">Output parameter with total record count.</param>
    /// <param name="propertyAliases">
    ///     Optional array of property aliases to load. If null, all properties are loaded.
    ///     If empty array, no custom properties are loaded (only system properties).
    /// </param>
    /// <param name="filter">Optional filter query.</param>
    /// <param name="ordering">The ordering specification.</param>
    /// <returns>A collection of content items for the specified page.</returns>
    /// <remarks>Here, <paramref name="filter" /> can be null but <paramref name="ordering" /> cannot.</remarks>
#pragma warning disable CS0618 // Type or member is obsolete
    IEnumerable<TEntity> GetPage(
        IQuery<TEntity>? query,
        long pageIndex,
        int pageSize,
        out long totalRecords,
        string[]? propertyAliases,
        IQuery<TEntity>? filter,
        Ordering? ordering)
        => GetPage(query, pageIndex, pageSize, out totalRecords, filter, ordering);
#pragma warning restore CS0618 // Type or member is obsolete

    /// <summary>
    ///     Gets a batch of content items in identifier order, starting after the content item with the given identifier.
    /// </summary>
    /// <param name="query">The base query for content items.</param>
    /// <param name="afterId">
    ///     The identifier of the last content item of the previous batch, or <see cref="int.MinValue" /> to start with
    ///     the first content item.
    /// </param>
    /// <param name="batchSize">The maximum number of content items to get.</param>
    /// <param name="propertyAliases">
    ///     Optional array of property aliases to load. If null, all properties are loaded.
    ///     If empty array, no custom properties are loaded (only system properties).
    /// </param>
    /// <param name="filter">Optional filter query.</param>
    /// <returns>The content items of the batch, in identifier order.</returns>
    /// <remarks>
    ///     Unlike a page, a batch doesn't skip the content items before it and isn't counted, so its cost doesn't grow
    ///     with its position. Use it to enumerate many content items, passing the identifier of the last content item of
    ///     each batch to get the next.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="batchSize" /> is zero or negative.</exception>
    // TODO (V19): Remove the default implementation.
    // It is inefficient, as it loads all content items for each batch, but returns the correct data for custom
    // implementations that don't provide this method.
    IEnumerable<TEntity> GetBatchAfterId(
        IQuery<TEntity>? query,
        int afterId,
        int batchSize,
        string[]? propertyAliases,
        IQuery<TEntity>? filter)
        => GetPage(query, 0, int.MaxValue, out _, propertyAliases, filter, Ordering.By("id")).TakeBatchAfterId(afterId, batchSize);

    /// <summary>
    ///     Checks the data integrity of content items.
    /// </summary>
    /// <param name="options">The options for the data integrity check.</param>
    /// <returns>A report containing the results of the integrity check.</returns>
    ContentDataIntegrityReport CheckDataIntegrity(ContentDataIntegrityReportOptions options);
}
