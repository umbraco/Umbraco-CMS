using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Persistence.Repositories;

public interface IContentVersionRepository : IRepository
{
    /// <summary>
    ///     Gets content versions eligible for cleanup, filtered to those older than the
    ///     specified date and limited to a maximum number of results, ordered oldest first.
    /// </summary>
    /// <param name="olderThan">Only versions with a date earlier than this are returned.</param>
    /// <param name="maxCount">The maximum number of versions to return, or <c>null</c> for no limit.</param>
    /// <returns>The content versions older than <paramref name="olderThan" />, oldest first.</returns>
    [Obsolete("Use the overload accepting asAtDate, defaultKeepAllVersionsNewerThanDays and maxCount, which applies each content type's cleanup policy. Scheduled for removal in Umbraco 21.")]
    IReadOnlyCollection<ContentVersionMeta> GetContentVersionsEligibleForCleanup(DateTime olderThan, int? maxCount);

    /// <summary>
    ///     Gets content versions eligible for cleanup according to each content type's cleanup policy,
    ///     limited to a maximum number of results, ordered oldest first.
    /// </summary>
    /// <remarks>
    ///     Versions of content types whose policy prevents cleanup are excluded, and each content type's own
    ///     <see cref="ContentVersionRetentionRules.KeepWithin" /> window is applied. Implementations should apply both in the
    ///     query, before <paramref name="maxCount" />, so that versions kept by policy cannot fill the result and hold back the
    ///     cleanup of other versions. Only the policies returned by <see cref="GetCleanupPolicies" />, the values saved in the
    ///     backoffice, are applied; per content type settings from configuration or code are not. The default implementation
    ///     applies the policies after <paramref name="maxCount" />, so versions kept by policy can still fill the result.
    /// </remarks>
    /// <param name="asAtDate">The date the keep-all periods are measured back from.</param>
    /// <param name="defaultKeepAllVersionsNewerThanDays">The keep-all period, in days, for content types whose policy does not set one.</param>
    /// <param name="maxCount">The maximum number of versions to return, or <c>null</c> for no limit.</param>
    /// <returns>The eligible content versions, oldest first.</returns>
    [Obsolete("Cleanup now loads whole content items through GetCleanupCandidates and GetVersionsForCleanup. Scheduled for removal in Umbraco 21.")]
    IReadOnlyCollection<ContentVersionMeta> GetContentVersionsEligibleForCleanup(DateTime asAtDate, int defaultKeepAllVersionsNewerThanDays, int? maxCount)
    {
        var policies = GetCleanupPolicies().ToDictionary(x => x.ContentTypeId);

        DateTime GetCutoff(ContentVersionCleanupPolicySettings? policy)
            => policy?.Rules.KeepWithin is CalendarDuration keepWithin
                ? keepWithin.SubtractFrom(asAtDate)
                : asAtDate.AddDays(-defaultKeepAllVersionsNewerThanDays);

        DateTime latestCutoff = policies.Values
            .Where(x => !x.PreventCleanup)
            .Select(GetCutoff)
            .Append(GetCutoff(null))
            .Max();

#pragma warning disable CS0618 // Type or member is obsolete
        return GetContentVersionsEligibleForCleanup(latestCutoff, maxCount)
#pragma warning restore CS0618 // Type or member is obsolete
            .Where(version =>
            {
                policies.TryGetValue(version.ContentTypeId, out ContentVersionCleanupPolicySettings? policy);
                return policy?.PreventCleanup is not true && version.VersionDate < GetCutoff(policy);
            })
            .ToArray();
    }

    // TODO (V21): Remove the default implementations of both GetCleanupCandidates overloads and GetVersionsForCleanup when GetContentVersionsEligibleForCleanup(DateTime, int?) is removed.

    /// <summary>
    ///     Gets content items that have a version that is not the current draft, not published, not pinned and dated on or
    ///     before <paramref name="cutoff" />, in content id order.
    /// </summary>
    /// <param name="afterContentId">Only items with a higher id are returned.</param>
    /// <param name="cutoff">Only versions dated on or before this make an item a candidate.</param>
    /// <param name="maxCount">The maximum number of items to return.</param>
    /// <returns>The candidate items, lowest content id first.</returns>
    IReadOnlyCollection<ContentVersionCleanupCandidate> GetCleanupCandidates(int afterContentId, DateTime cutoff, int maxCount)
#pragma warning disable CS0618 // Type or member is obsolete
        => GetContentVersionsEligibleForCleanup(cutoff == DateTime.MaxValue ? cutoff : cutoff.AddTicks(1), null)
#pragma warning restore CS0618 // Type or member is obsolete
            .Where(x => x.ContentId > afterContentId)
            .Select(x => new ContentVersionCleanupCandidate(x.ContentId, x.ContentTypeId))
            .Distinct()
            .OrderBy(x => x.ContentId)
            .Take(maxCount)
            .ToArray();

    /// <summary>
    ///     Gets content items that match <paramref name="filter" />, in content id order.
    /// </summary>
    /// <remarks>
    ///     Every version counts for the filter, including the current draft, published and pinned versions, as a new version of
    ///     any kind can make older ones deletable. The default implementation ignores the version dates, so it can return more
    ///     items than match.
    /// </remarks>
    /// <param name="afterContentId">Only items with a higher id are returned.</param>
    /// <param name="filter">The content types and version dates to look for.</param>
    /// <param name="maxCount">The maximum number of items to return.</param>
    /// <returns>The candidate items, lowest content id first.</returns>
    IReadOnlyCollection<ContentVersionCleanupCandidate> GetCleanupCandidates(int afterContentId, ContentVersionCleanupFilter filter, int maxCount)
        => GetCleanupCandidates(afterContentId, DateTime.MaxValue, int.MaxValue)
            .Where(x => filter.ContentTypeIds.Contains(x.ContentTypeId))
            .Take(maxCount)
            .ToArray();

    /// <summary>
    ///     Gets every version of the given content items, including the current draft, published and pinned versions.
    /// </summary>
    /// <remarks>
    ///     The default implementation only returns the versions that <c>GetContentVersionsEligibleForCleanup</c> returns, without
    ///     the current draft, published and pinned versions, so the retention rules can keep more versions than they would with
    ///     every version.
    /// </remarks>
    /// <param name="contentIds">The ids of the content items.</param>
    /// <returns>The versions of the items.</returns>
    IReadOnlyCollection<ContentVersionMeta> GetVersionsForCleanup(IReadOnlyCollection<int> contentIds)
    {
        var ids = contentIds.ToHashSet();
#pragma warning disable CS0618 // Type or member is obsolete
        return GetContentVersionsEligibleForCleanup(DateTime.MaxValue.Date, null)
#pragma warning restore CS0618 // Type or member is obsolete
            .Where(x => ids.Contains(x.ContentId))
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
