using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Default implementation of the content version cleanup policy that selects the content versions to delete by applying
/// the retention rules that <see cref="IContentTypeVersionCleanupPolicyResolver" /> resolves for each content type.
/// </summary>
/// <remarks>Nothing is deleted for a content type with invalid settings; an error is logged for it on every full cleanup.</remarks>
public class DefaultContentVersionCleanupPolicy : IContentVersionCleanupPolicy
{
    private readonly IContentTypeService _contentTypeService;
    private readonly IContentTypeVersionCleanupPolicyResolver _policyResolver;
    private readonly ILogger<DefaultContentVersionCleanupPolicy> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultContentVersionCleanupPolicy"/> class.
    /// </summary>
    /// <param name="contentTypeService">The content type service.</param>
    /// <param name="policyResolver">Resolves the cleanup policy of each content type.</param>
    /// <param name="logger">The logger.</param>
    public DefaultContentVersionCleanupPolicy(
        IContentTypeService contentTypeService,
        IContentTypeVersionCleanupPolicyResolver policyResolver,
        ILogger<DefaultContentVersionCleanupPolicy> logger)
    {
        _contentTypeService = contentTypeService;
        _policyResolver = policyResolver;
        _logger = logger;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultContentVersionCleanupPolicy"/> class.
    /// </summary>
    [Obsolete("Please use the constructor that takes IContentTypeService, IContentTypeVersionCleanupPolicyResolver and ILogger<DefaultContentVersionCleanupPolicy>. Scheduled for removal in Umbraco 21.")]
    public DefaultContentVersionCleanupPolicy(
        IOptions<ContentSettings> contentSettings,
        ICoreScopeProvider scopeProvider,
        IDocumentVersionRepository documentVersionRepository)
        : this(
            StaticServiceProvider.Instance.GetRequiredService<IContentTypeService>(),
            StaticServiceProvider.Instance.GetRequiredService<IContentTypeVersionCleanupPolicyResolver>(),
            StaticServiceProvider.Instance.GetRequiredService<ILogger<DefaultContentVersionCleanupPolicy>>())
    {
    }

    /// <inheritdoc />
    [Obsolete("Use SelectVersionsToDelete instead. Scheduled for removal in Umbraco 21.")]
    public IEnumerable<ContentVersionMeta> Apply(DateTime asAtDate, IEnumerable<ContentVersionMeta> items)
        => SelectVersionsToDelete(asAtDate, items);

    /// <inheritdoc />
    public IEnumerable<ContentVersionMeta> SelectVersionsToDelete(DateTime asAtDate, IEnumerable<ContentVersionMeta> versions)
    {
        var policies = new Dictionary<int, ContentTypeVersionCleanupPolicy>();
        var versionsToDelete = new List<ContentVersionMeta>();

        foreach (IGrouping<ContentVersionGroupKey, ContentVersionMeta> group in versions.GroupBy(GetGroupKey))
        {
            ContentVersionMeta[] itemVersions = group.ToArray();
            ContentTypeVersionCleanupPolicy policy = GetPolicy(itemVersions[0].ContentTypeId, policies);
            if (policy.PreventCleanup)
            {
                continue;
            }

            IReadOnlySet<int> keep = ContentVersionRetentionEvaluator.GetVersionIdsToKeep(itemVersions, policy.Rules, asAtDate);
            versionsToDelete.AddRange(itemVersions.Where(x => keep.Contains(x.VersionId) is false));
        }

        return versionsToDelete;
    }

    /// <inheritdoc />
    public DateTime GetCandidateCutoff(DateTime asAtDate)
    {
        var rules = new List<ContentVersionRetentionRules> { _policyResolver.Resolve(null).Rules };
        foreach (IContentType contentType in _contentTypeService.GetAll())
        {
            ContentTypeVersionCleanupPolicy policy = _policyResolver.Resolve(contentType);
            if (policy.ValidationErrors.Count > 0)
            {
                _logger.LogError(
                    "The version cleanup settings of content type {ContentTypeAlias} are invalid, so none of its versions are cleaned up: {ValidationErrors}",
                    contentType.Alias,
                    string.Join(" ", policy.ValidationErrors));
            }

            if (policy.PreventCleanup is false)
            {
                rules.Add(policy.Rules);
            }
        }

        // Every version inside its content type's KeepWithin window is kept, so the latest of these cutoffs covers every content type.
        return rules.Max(x => x.KeepWithin is { IsZero: false } keepWithin ? keepWithin.SubtractFrom(asAtDate) : asAtDate);
    }

    /// <inheritdoc />
    /// <remarks>
    ///     Only content types with a rule that works in hours are included. Their versions can become deletable when a newer
    ///     version is saved, or when they leave the window of a duration rule.
    /// </remarks>
    public IReadOnlyCollection<ContentVersionCleanupFilter> GetIncrementalCleanupFilters(DateTime sinceDate, DateTime asAtDate)
    {
        return _contentTypeService.GetAll()
            .Select(contentType => (contentType.Id, Policy: _policyResolver.Resolve(contentType)))
            .Where(x => x.Policy.PreventCleanup is false)
            .Select(x => (x.Id, x.Policy.Rules))
            .Where(x => HasHourlyRule(x.Rules))
            .GroupBy(x => (x.Rules.KeepWithin, x.Rules.KeepWithinHourly, x.Rules.KeepWithinDaily, x.Rules.KeepWithinWeekly, x.Rules.KeepWithinMonthly, x.Rules.KeepWithinYearly))
            .Select(group => new ContentVersionCleanupFilter(
                group.Select(x => x.Id).ToArray(),
                GetDurations(group.First().Rules)
                    .Select(duration => new ContentVersionDateRange(duration.SubtractFrom(sinceDate), duration.SubtractFrom(asAtDate)))
                    .Prepend(new ContentVersionDateRange(sinceDate, asAtDate))
                    .Where(range => range.After < range.UpTo)
                    .Distinct()
                    .ToArray()))
            .ToArray();
    }

    private static bool HasHourlyRule(ContentVersionRetentionRules rules)
        => rules.KeepHourly is not (null or 0)
            || rules.KeepWithinHourly is { IsZero: false }
            || GetDurations(rules).Any(duration => duration.Hours > 0);

    private static IEnumerable<CalendarDuration> GetDurations(ContentVersionRetentionRules rules)
        => new[] { rules.KeepWithin, rules.KeepWithinHourly, rules.KeepWithinDaily, rules.KeepWithinWeekly, rules.KeepWithinMonthly, rules.KeepWithinYearly }
            .OfType<CalendarDuration>()
            .Where(duration => duration.IsZero is false);

    private static ContentVersionGroupKey GetGroupKey(ContentVersionMeta version) => new(version.ContentId);

    private ContentTypeVersionCleanupPolicy GetPolicy(int contentTypeId, Dictionary<int, ContentTypeVersionCleanupPolicy> policies)
    {
        if (policies.TryGetValue(contentTypeId, out ContentTypeVersionCleanupPolicy? policy) is false)
        {
            policy = _policyResolver.Resolve(_contentTypeService.Get(contentTypeId));
            policies[contentTypeId] = policy;
        }

        return policy;
    }
}

/// <summary>
///     Identifies the versions that share one version history, so retention rules apply to them together.
/// </summary>
internal readonly record struct ContentVersionGroupKey(int ContentId);
