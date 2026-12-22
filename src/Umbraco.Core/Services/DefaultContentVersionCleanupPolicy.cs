using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using ContentVersionCleanupPolicySettings = Umbraco.Cms.Core.Models.ContentVersionCleanupPolicySettings;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Default implementation of the content version cleanup policy that determines which content versions
/// should be cleaned up based on configuration settings and per-content-type overrides.
/// </summary>
public class DefaultContentVersionCleanupPolicy : IContentVersionCleanupPolicy
{
    private readonly IOptions<ContentSettings> _contentSettings;
    private readonly IDocumentVersionRepository _documentVersionRepository;
    private readonly ICoreScopeProvider _scopeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultContentVersionCleanupPolicy"/> class.
    /// </summary>
    /// <param name="contentSettings">The content settings options.</param>
    /// <param name="scopeProvider">The scope provider.</param>
    /// <param name="documentVersionRepository">The document version repository.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    public DefaultContentVersionCleanupPolicy(
        IOptions<ContentSettings> contentSettings,
        ICoreScopeProvider scopeProvider,
        IDocumentVersionRepository documentVersionRepository)
    {
        _contentSettings = contentSettings ?? throw new ArgumentNullException(nameof(contentSettings));
        _scopeProvider = scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));
        _documentVersionRepository = documentVersionRepository ??
                                     throw new ArgumentNullException(nameof(documentVersionRepository));
    }

    /// <inheritdoc />
    public IEnumerable<ContentVersionMeta> Apply(DateTime asAtDate, IEnumerable<ContentVersionMeta> items)
    {
        // Note: Not checking global enable flag, that's handled in the scheduled job.
        // If this method is called and policy is globally disabled someone has chosen to run in code.
        Configuration.Models.ContentVersionCleanupPolicySettings globalPolicy =
            _contentSettings.Value.ContentVersionCleanupPolicy;

        var theRest = new List<ContentVersionMeta>();

        using (ICoreScope scope = _scopeProvider.CreateCoreScope())
        {
            var policyOverrides = _documentVersionRepository.GetCleanupPolicies()
                .ToDictionary(x => x.ContentTypeId);

            foreach (ContentVersionMeta version in items)
            {
                TimeSpan age = asAtDate - version.VersionDate;

                ContentVersionCleanupPolicySettings? overrides = GetOverridePolicy(version, policyOverrides);

#pragma warning disable CS0618 // Type or member is obsolete
                var keepAll = overrides?.KeepAllVersionsNewerThanDays ?? globalPolicy.KeepAllVersionsNewerThanDays;
                var keepLatest = overrides?.KeepLatestVersionPerDayForDays ??
                                 globalPolicy.KeepLatestVersionPerDayForDays;
#pragma warning restore CS0618 // Type or member is obsolete
                var preventCleanup = overrides?.PreventCleanup ?? false;

                if (preventCleanup)
                {
                    continue;
                }

                if (age.TotalDays <= keepAll)
                {
                    continue;
                }

                if (age.TotalDays > keepLatest)
                {
                    yield return version;
                    continue;
                }

                theRest.Add(version);
            }

            var grouped = theRest.GroupBy(x => new { x.ContentId, x.VersionDate.Date });

            foreach (var group in grouped)
            {
                foreach (ContentVersionMeta version in group.OrderByDescending(x => x.VersionId).Skip(1))
                {
                    yield return version;
                }
            }

            scope.Complete();
        }
    }

    private ContentVersionCleanupPolicySettings? GetOverridePolicy(
        ContentVersionMeta version,
        IDictionary<int, ContentVersionCleanupPolicySettings>? overrides)
    {
        if (overrides is null)
        {
            return null;
        }

        _ = overrides.TryGetValue(version.ContentTypeId, out ContentVersionCleanupPolicySettings? value);

        return value;
    }
}
