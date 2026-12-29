using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Core.Services;

public interface IElementVersionService
{
    /// <summary>
    ///     Removes historic content versions according to a policy.
    /// </summary>
    IReadOnlyCollection<ContentVersionMeta> PerformContentVersionCleanup(DateTime asAtDate);

    /// <summary>
    ///     Removes historic content versions that may have become deletable since a previous cleanup, for policies with rules
    ///     that have to be applied more often than a full cleanup runs.
    /// </summary>
    /// <param name="sinceDate">The date of the previous cleanup.</param>
    /// <param name="asAtDate">The date to use when applying cleanup policies.</param>
    /// <returns>A collection of version metadata for the versions that were cleaned up.</returns>
    /// <remarks>The default implementation performs a full cleanup.</remarks>
    IReadOnlyCollection<ContentVersionMeta> PerformIncrementalContentVersionCleanup(DateTime sinceDate, DateTime asAtDate)
        => PerformContentVersionCleanup(asAtDate);

    ContentVersionMeta? Get(int versionId);
    Task<Attempt<PagedModel<ContentVersionMeta>?, ContentVersionOperationStatus>> GetPagedContentVersionsAsync(Guid contentId, string? culture, int skip, int take);
    Task<Attempt<IElement?, ContentVersionOperationStatus>> GetAsync(Guid versionId);

    Task<Attempt<ContentVersionOperationStatus>> SetPreventCleanupAsync(Guid versionId, bool preventCleanup, Guid userKey);
    Task<Attempt<ContentVersionOperationStatus>> RollBackAsync(Guid versionId, string? culture, Guid userKey);
}
