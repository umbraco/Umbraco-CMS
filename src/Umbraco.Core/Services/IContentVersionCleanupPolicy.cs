using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Used to select historic content versions for cleanup.
/// </summary>
public interface IContentVersionCleanupPolicy
{
    /// <summary>
    ///     Filters a set of candidates historic content versions for cleanup according to policy settings.
    /// </summary>
    /// <remarks>
    ///     Implementers should implement <see cref="SelectVersionsToDelete" /> instead; <see cref="Apply" /> may delegate to it, as
    ///     <see cref="DefaultContentVersionCleanupPolicy" /> does.
    /// </remarks>
    [Obsolete("Implement SelectVersionsToDelete, which receives every version of each content item. Scheduled for removal in Umbraco 21.")]
    IEnumerable<ContentVersionMeta> Apply(DateTime asAtDate, IEnumerable<ContentVersionMeta> items);

    // TODO (V21): Remove the default implementation of SelectVersionsToDelete when Apply is removed.

    /// <summary>
    ///     Selects the versions to delete from every version of one or more content items.
    /// </summary>
    /// <param name="asAtDate">The date the cleanup runs at.</param>
    /// <param name="versions">
    ///     Every version of each content item to consider, including the current draft, the published version, pinned
    ///     versions and the versions of content types that prevent cleanup.
    /// </param>
    /// <returns>The versions to delete.</returns>
    /// <remarks>
    ///     <para>
    ///         Never return the current draft, the published version or a pinned version, or a version of a content type
    ///         whose settings prevent cleanup.
    ///     </para>
    ///     <para>
    ///         The default implementation passes <see cref="Apply" /> only the versions that are not the current draft, not
    ///         published, not pinned, not of a content type that prevents cleanup, and dated before the content type's
    ///         <see cref="ContentVersionRetentionRules.KeepWithin" /> window counted back from <paramref name="asAtDate" />.
    ///     </para>
    /// </remarks>
    IEnumerable<ContentVersionMeta> SelectVersionsToDelete(DateTime asAtDate, IEnumerable<ContentVersionMeta> versions)
    {
        ContentVersionRetentionRules globalRules = StaticServiceProvider.Instance
            .GetRequiredService<IOptionsMonitor<ContentSettings>>().CurrentValue.ContentVersionCleanupPolicy.GetRetentionRules();
        IContentTypeService contentTypeService = StaticServiceProvider.Instance.GetRequiredService<IContentTypeService>();
        IOptionsFactory<ContentTypeVersionCleanupPolicySettings> settingsFactory = StaticServiceProvider.Instance
            .GetRequiredService<IOptionsFactory<ContentTypeVersionCleanupPolicySettings>>();
        var cutoffByContentType = new Dictionary<int, DateTime?>();

        DateTime? GetCutoff(int contentTypeId)
        {
            if (cutoffByContentType.TryGetValue(contentTypeId, out DateTime? cutoff))
            {
                return cutoff;
            }

            ContentTypeVersionCleanupPolicySettings settings = contentTypeService.Get(contentTypeId)?.Alias is string alias
                ? settingsFactory.Create(alias)
                : new ContentTypeVersionCleanupPolicySettings();
            cutoff = settings.PreventCleanup is true
                ? null
                : settings.GetRetentionRules().InheritFrom(globalRules).KeepWithin?.SubtractFrom(asAtDate) ?? asAtDate;
            cutoffByContentType[contentTypeId] = cutoff;
            return cutoff;
        }

        ContentVersionMeta[] eligible = versions
            .Where(version => version is { CurrentDraftVersion: false, CurrentPublishedVersion: false, PreventCleanup: false }
                && GetCutoff(version.ContentTypeId) is DateTime cutoff
                && version.VersionDate < cutoff)
            .OrderBy(version => version.VersionDate)
            .ThenBy(version => version.VersionId)
            .ToArray();

#pragma warning disable CS0618 // Type or member is obsolete
        return Apply(asAtDate, eligible);
#pragma warning restore CS0618 // Type or member is obsolete
    }

    /// <summary>
    ///     Gets a date that every version this policy may delete is dated on or before, so the caller can skip content items
    ///     that have no older versions.
    /// </summary>
    /// <param name="asAtDate">The date the cleanup runs at.</param>
    /// <returns>The cutoff date; the default, <paramref name="asAtDate" />, skips nothing.</returns>
    DateTime GetCandidateCutoff(DateTime asAtDate) => asAtDate;

    /// <summary>
    ///     Gets filters for the content items to look at in the cleanups between two full ones, which run several times a day.
    /// </summary>
    /// <param name="sinceDate">The date of the previous cleanup.</param>
    /// <param name="asAtDate">The date the cleanup runs at.</param>
    /// <returns>
    ///     The filters, which can be empty when nothing has to be deleted before the next full cleanup; or <c>null</c>, the
    ///     default, when the policy can't tell, so that every cleanup is a full one.
    /// </returns>
    IReadOnlyCollection<ContentVersionCleanupFilter>? GetIncrementalCleanupFilters(DateTime sinceDate, DateTime asAtDate) => null;
}
