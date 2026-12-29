using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Persistence.Repositories;

/// <summary>
///     Represents a repository for document version operations.
/// </summary>
public interface IDocumentVersionRepository : IRepository
{
    /// <summary>
    ///     Gets a list of all historic content versions.
    /// </summary>
    [Obsolete("Use the overload accepting asAtDate, defaultKeepAllVersionsNewerThanDays and maxCount. Scheduled for removal in Umbraco 19.")]
    IReadOnlyCollection<ContentVersionMeta> GetDocumentVersionsEligibleForCleanup();

    /// <summary>
    ///     Gets document versions eligible for cleanup, filtered to those older than the
    ///     specified date and limited to a maximum number of results, ordered oldest first.
    /// </summary>
    /// <param name="olderThan">Only versions with a date earlier than this are returned.</param>
    /// <param name="maxCount">The maximum number of versions to return, or <c>null</c> for no limit.</param>
    /// <returns>The document versions older than <paramref name="olderThan" />, oldest first.</returns>
    [Obsolete("Use the overload accepting asAtDate, defaultKeepAllVersionsNewerThanDays and maxCount, which applies each content type's cleanup policy. Scheduled for removal in Umbraco 21.")]
    IReadOnlyCollection<ContentVersionMeta> GetDocumentVersionsEligibleForCleanup(DateTime olderThan, int? maxCount)
#pragma warning disable CS0618 // Type or member is obsolete
        => GetDocumentVersionsEligibleForCleanup();
#pragma warning restore CS0618 // Type or member is obsolete

    /// <summary>
    ///     Gets document versions eligible for cleanup according to each content type's cleanup policy,
    ///     limited to a maximum number of results, ordered oldest first.
    /// </summary>
    /// <remarks>
    ///     Versions of content types whose policy prevents cleanup are excluded, and each content type's own
    ///     keep-all period is applied. Implementations should apply both in the query, before <paramref name="maxCount" />,
    ///     so that versions kept by policy cannot fill the result and hold back the cleanup of other versions.
    ///     The default implementation applies the policies after <paramref name="maxCount" />, so versions kept by
    ///     policy can still fill the result; override it to apply them in the query instead.
    /// </remarks>
    /// <param name="asAtDate">The date the keep-all periods are measured back from.</param>
    /// <param name="defaultKeepAllVersionsNewerThanDays">The keep-all period, in days, for content types whose policy does not set one.</param>
    /// <param name="maxCount">The maximum number of versions to return, or <c>null</c> for no limit.</param>
    /// <returns>The eligible document versions, oldest first.</returns>
    // TODO (V20): Remove the default implementation.
    IReadOnlyCollection<ContentVersionMeta> GetDocumentVersionsEligibleForCleanup(DateTime asAtDate, int defaultKeepAllVersionsNewerThanDays, int? maxCount)
    {
        var policies = GetCleanupPolicies().ToDictionary(x => x.ContentTypeId);

        DateTime GetCutoff(ContentVersionCleanupPolicySettings? policy)
            => asAtDate.AddDays(-(policy?.KeepAllVersionsNewerThanDays ?? defaultKeepAllVersionsNewerThanDays));

        DateTime latestCutoff = policies.Values
            .Where(x => !x.PreventCleanup)
            .Select(GetCutoff)
            .Append(GetCutoff(null))
            .Max();

#pragma warning disable CS0618 // Type or member is obsolete
        return GetDocumentVersionsEligibleForCleanup(latestCutoff, maxCount)
#pragma warning restore CS0618 // Type or member is obsolete
            .Where(version =>
            {
                policies.TryGetValue(version.ContentTypeId, out ContentVersionCleanupPolicySettings? policy);
                return policy?.PreventCleanup is not true && version.VersionDate < GetCutoff(policy);
            })
            .ToArray();
    }

    /// <summary>
    ///     Gets cleanup policy override settings per content type.
    /// </summary>
    /// <returns>The cleanup policy settings of each content type that has them.</returns>
    IReadOnlyCollection<ContentVersionCleanupPolicySettings> GetCleanupPolicies();

    /// <summary>
    ///     Gets paginated content versions for given content id paginated.
    /// </summary>
    /// <param name="contentId">The id of the content item.</param>
    /// <param name="pageIndex">The zero-based index of the page to return.</param>
    /// <param name="pageSize">The number of versions per page.</param>
    /// <param name="totalRecords">The total number of matching versions across all pages.</param>
    /// <param name="languageId">The id of the language to return versions for, or <c>null</c> for invariant versions.</param>
    /// <returns>The page of content versions, newest first.</returns>
    IEnumerable<ContentVersionMeta> GetPagedItemsByContentId(int contentId, long pageIndex, int pageSize, out long totalRecords, int? languageId = null);

    /// <summary>
    ///     Deletes multiple content versions by ID.
    /// </summary>
    void DeleteVersions(IEnumerable<int> versionIds);

    /// <summary>
    ///     Updates the prevent cleanup flag on a content version.
    /// </summary>
    void SetPreventCleanup(int versionId, bool preventCleanup);

    /// <summary>
    ///     Gets the content version metadata for a specific version.
    /// </summary>
    ContentVersionMeta? Get(int versionId);
}
