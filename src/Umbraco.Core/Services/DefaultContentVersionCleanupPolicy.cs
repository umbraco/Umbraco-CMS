using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Default implementation of the content version cleanup policy that selects the content versions to delete by applying
/// the retention rules of the global settings, overridden per content type by the <see cref="ContentTypeVersionCleanupPolicySettings" /> named options.
/// </summary>
public class DefaultContentVersionCleanupPolicy : IContentVersionCleanupPolicy
{
    private readonly IOptionsMonitor<ContentSettings> _contentSettings;
    private readonly IContentTypeService _contentTypeService;
    private readonly IOptionsFactory<ContentTypeVersionCleanupPolicySettings> _contentTypeSettingsFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultContentVersionCleanupPolicy"/> class.
    /// </summary>
    /// <param name="contentSettings">The content settings, holding the global cleanup policy.</param>
    /// <param name="contentTypeService">The content type service, used to find the alias of a content type.</param>
    /// <param name="contentTypeSettingsFactory">Creates the cleanup settings of a content type by alias.</param>
    public DefaultContentVersionCleanupPolicy(
        IOptionsMonitor<ContentSettings> contentSettings,
        IContentTypeService contentTypeService,
        IOptionsFactory<ContentTypeVersionCleanupPolicySettings> contentTypeSettingsFactory)
    {
        _contentSettings = contentSettings;
        _contentTypeService = contentTypeService;
        _contentTypeSettingsFactory = contentTypeSettingsFactory;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultContentVersionCleanupPolicy"/> class.
    /// </summary>
    [Obsolete("Please use the constructor that takes IOptionsMonitor<ContentSettings>, IContentTypeService and IOptionsFactory<ContentTypeVersionCleanupPolicySettings>. Scheduled for removal in Umbraco 21.")]
    public DefaultContentVersionCleanupPolicy(
        IOptions<ContentSettings> contentSettings,
        ICoreScopeProvider scopeProvider,
        IDocumentVersionRepository documentVersionRepository)
        : this(
            StaticServiceProvider.Instance.GetRequiredService<IOptionsMonitor<ContentSettings>>(),
            StaticServiceProvider.Instance.GetRequiredService<IContentTypeService>(),
            StaticServiceProvider.Instance.GetRequiredService<IOptionsFactory<ContentTypeVersionCleanupPolicySettings>>())
    {
    }

    /// <inheritdoc />
    [Obsolete("Use SelectVersionsToDelete instead. Scheduled for removal in Umbraco 21.")]
    public IEnumerable<ContentVersionMeta> Apply(DateTime asAtDate, IEnumerable<ContentVersionMeta> items)
        => SelectVersionsToDelete(asAtDate, items);

    /// <inheritdoc />
    public IEnumerable<ContentVersionMeta> SelectVersionsToDelete(DateTime asAtDate, IEnumerable<ContentVersionMeta> versions)
    {
        ContentVersionRetentionRules globalRules = _contentSettings.CurrentValue.ContentVersionCleanupPolicy.GetRetentionRules();
        var settingsByContentType = new Dictionary<int, ContentTypeVersionCleanupPolicySettings>();
        var versionsToDelete = new List<ContentVersionMeta>();

        foreach (IGrouping<ContentVersionGroupKey, ContentVersionMeta> group in versions.GroupBy(GetGroupKey))
        {
            ContentVersionMeta[] itemVersions = group.ToArray();
            ContentTypeVersionCleanupPolicySettings settings = GetContentTypeSettings(itemVersions[0].ContentTypeId, settingsByContentType);
            if (settings.PreventCleanup is true)
            {
                continue;
            }

            ContentVersionRetentionRules rules = settings.GetRetentionRules().InheritFrom(globalRules);
            IReadOnlySet<int> keep = ContentVersionRetentionEvaluator.GetVersionIdsToKeep(itemVersions, rules, asAtDate);
            versionsToDelete.AddRange(itemVersions.Where(x => keep.Contains(x.VersionId) is false));
        }

        return versionsToDelete;
    }

    /// <inheritdoc />
    public DateTime GetCandidateCutoff(DateTime asAtDate)
    {
        ContentVersionRetentionRules globalRules = _contentSettings.CurrentValue.ContentVersionCleanupPolicy.GetRetentionRules();

        // Every version inside its content type's KeepWithin window is kept, so the latest of these cutoffs covers every content type.
        return _contentTypeService.GetAll()
            .Select(contentType => _contentTypeSettingsFactory.Create(contentType.Alias))
            .Where(settings => settings.PreventCleanup is not true)
            .Select(settings => settings.GetRetentionRules().InheritFrom(globalRules))
            .Append(globalRules)
            .Select(rules => rules.KeepWithin is { IsZero: false } keepWithin ? keepWithin.SubtractFrom(asAtDate) : asAtDate)
            .Max();
    }

    /// <inheritdoc />
    /// <remarks>
    ///     Only content types with a rule that works in hours are included. Their versions can become deletable when a newer
    ///     version is saved, or when they leave the window of a duration rule.
    /// </remarks>
    public IReadOnlyCollection<ContentVersionCleanupFilter> GetIncrementalCleanupFilters(DateTime sinceDate, DateTime asAtDate)
    {
        ContentVersionRetentionRules globalRules = _contentSettings.CurrentValue.ContentVersionCleanupPolicy.GetRetentionRules();

        return _contentTypeService.GetAll()
            .Select(contentType => (contentType.Id, Settings: _contentTypeSettingsFactory.Create(contentType.Alias)))
            .Where(x => x.Settings.PreventCleanup is not true)
            .Select(x => (x.Id, Rules: x.Settings.GetRetentionRules().InheritFrom(globalRules)))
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

    private ContentTypeVersionCleanupPolicySettings GetContentTypeSettings(int contentTypeId, Dictionary<int, ContentTypeVersionCleanupPolicySettings> settingsByContentType)
    {
        if (settingsByContentType.TryGetValue(contentTypeId, out ContentTypeVersionCleanupPolicySettings? settings))
        {
            return settings;
        }

        settings = _contentTypeService.Get(contentTypeId)?.Alias is string alias
            ? _contentTypeSettingsFactory.Create(alias)
            : new ContentTypeVersionCleanupPolicySettings();
        settingsByContentType[contentTypeId] = settings;
        return settings;
    }
}

/// <summary>
///     Identifies the versions that share one version history, so retention rules apply to them together.
/// </summary>
internal readonly record struct ContentVersionGroupKey(int ContentId);
