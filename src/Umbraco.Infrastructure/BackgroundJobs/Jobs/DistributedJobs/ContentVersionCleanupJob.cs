using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Infrastructure.BackgroundJobs.Jobs.DistributedJobs;

/// <summary>
///     Recurring hosted service that executes the content history cleanup.
/// </summary>
/// <remarks>
///     The first run after startup and one run every 24 hours are full cleanups; the runs in between are incremental. A
///     cleanup that is stopped by the maximum number of versions to delete is not completed, so the next run continues it.
/// </remarks>
internal class ContentVersionCleanupJob : IDistributedBackgroundJob
{
    /// <inheritdoc />
    public string Name => "ContentVersionCleanupJob";

    /// <inheritdoc />
    public TimeSpan Period => TimeSpan.FromHours(1);

    private static readonly TimeSpan _fullCleanupInterval = TimeSpan.FromHours(24);

    private readonly ILogger<ContentVersionCleanupJob> _logger;
    private readonly IContentVersionService _contentVersionService;
    private readonly IElementVersionService _elementVersionService;
    private readonly IOptionsMonitor<ContentSettings> _settingsMonitor;
    private readonly IKeyValueService _keyValueService;
    private readonly TimeProvider _timeProvider;
    private readonly DateTime _startedAt;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ContentVersionCleanupJob" /> class.
    /// </summary>
    public ContentVersionCleanupJob(
        ILogger<ContentVersionCleanupJob> logger,
        IOptionsMonitor<ContentSettings> settingsMonitor,
        IContentVersionService contentVersionService,
        IElementVersionService elementVersionService,
        IKeyValueService keyValueService,
        TimeProvider timeProvider)
    {
        _logger = logger;
        _settingsMonitor = settingsMonitor;
        _contentVersionService = contentVersionService;
        _elementVersionService = elementVersionService;
        _keyValueService = keyValueService;
        _timeProvider = timeProvider;
        _startedAt = timeProvider.GetUtcNow().UtcDateTime;
    }

    /// <inheritdoc />
    public Task ExecuteAsync()
    {
        // Globally disabled by feature flag
        if (!_settingsMonitor.CurrentValue.ContentVersionCleanupPolicy.EnableCleanup)
        {
            _logger.LogInformation(
                "ContentVersionCleanup task will not run as it has been globally disabled via configuration");
            return Task.CompletedTask;
        }

        DateTime asAtDate = _timeProvider.GetUtcNow().UtcDateTime;

        CleanupVersions(
            UmbracoObjectTypes.Document,
            asAtDate,
            _contentVersionService.PerformContentVersionCleanup,
            _contentVersionService.PerformIncrementalContentVersionCleanup);
        CleanupVersions(
            UmbracoObjectTypes.Element,
            asAtDate,
            _elementVersionService.PerformContentVersionCleanup,
            _elementVersionService.PerformIncrementalContentVersionCleanup);

        return Task.CompletedTask;
    }

    private void CleanupVersions(
        UmbracoObjectTypes objectType,
        DateTime asAtDate,
        Func<DateTime, IReadOnlyCollection<ContentVersionMeta>> fullCleanup,
        Func<DateTime, DateTime, IReadOnlyCollection<ContentVersionMeta>> incrementalCleanup)
    {
        var lastFullRunKey = $"Umbraco.Core.ContentVersionCleanup.{objectType}.LastFullRun";
        var lastRunKey = $"Umbraco.Core.ContentVersionCleanup.{objectType}.LastRun";

        DateTime? incrementalSince = IsFullCleanupDue(GetDate(lastFullRunKey), asAtDate) ? null : GetDate(lastRunKey);
        IReadOnlyCollection<ContentVersionMeta> deletedVersions = incrementalSince is DateTime sinceDate
            ? incrementalCleanup(sinceDate, asAtDate)
            : fullCleanup(asAtDate);

        var maxToDelete = _settingsMonitor.CurrentValue.ContentVersionCleanupPolicy.MaxVersionsToDeletePerRun;
        if (maxToDelete <= 0 || deletedVersions.Count < maxToDelete)
        {
            if (incrementalSince is null)
            {
                SetDate(lastFullRunKey, asAtDate);
            }

            SetDate(lastRunKey, asAtDate);
        }

        var entityType = objectType.GetUdiType();
        if (deletedVersions.Count > 0)
        {
            _logger.LogInformation("Deleted {Count} {EntityType} version(s)", deletedVersions.Count, entityType);
        }
        else
        {
            _logger.LogDebug("Cleanup complete for {EntityType} versions, no items were deleted", entityType);
        }
    }

    private bool IsFullCleanupDue(DateTime? lastFullRun, DateTime asAtDate)
        => lastFullRun is not DateTime date
            || date < _startedAt
            || date > asAtDate
            || asAtDate - date >= _fullCleanupInterval;

    private DateTime? GetDate(string key)
        => DateTime.TryParseExact(_keyValueService.GetValue(key), "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime date) ? date : null;

    private void SetDate(string key, DateTime date) => _keyValueService.SetValue(key, date.ToString("O", CultureInfo.InvariantCulture));
}
