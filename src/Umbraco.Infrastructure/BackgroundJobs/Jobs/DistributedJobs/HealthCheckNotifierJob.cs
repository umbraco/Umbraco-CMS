// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.HealthChecks;
using Umbraco.Cms.Core.HealthChecks.NotificationMethods;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;

namespace Umbraco.Cms.Infrastructure.BackgroundJobs.Jobs.DistributedJobs;

/// <summary>
///     Hosted service implementation for recurring health check notifications.
/// </summary>
internal class HealthCheckNotifierJob : IDistributedBackgroundJob
{
    /// <inheritdoc />
    public string Name => "HealthCheckNotifierJob";

    /// <inheritdoc/>
    public TimeSpan Period { get; private set; }

    private readonly HealthCheckCollection _healthChecks;
    private readonly HealthCheckNotificationMethodCollection _notifications;
    private readonly IProfilingLogger _profilingLogger;
    private readonly IEventAggregator _eventAggregator;
    private readonly ICoreScopeProvider _scopeProvider;
    private HealthChecksSettings _healthChecksSettings;

    /// <summary>
    ///     Initializes a new instance of the <see cref="HealthCheckNotifierJob" /> class.
    /// </summary>
    /// <param name="healthChecksSettings">The configuration for health check settings.</param>
    /// <param name="healthChecks">The collection of healthchecks.</param>
    /// <param name="notifications">The collection of healthcheck notification methods.</param>
    /// <param name="scopeProvider">Provides scopes for database operations.</param>
    /// <param name="profilingLogger">The profiling logger.</param>
    /// <param name="eventAggregator">The event aggregator for publishing notifications.</param>
    public HealthCheckNotifierJob(
        IOptionsMonitor<HealthChecksSettings> healthChecksSettings,
        HealthCheckCollection healthChecks,
        HealthCheckNotificationMethodCollection notifications,
        ICoreScopeProvider scopeProvider,
        IProfilingLogger profilingLogger,
        IEventAggregator eventAggregator)
    {
        _healthChecksSettings = healthChecksSettings.CurrentValue;
        _healthChecks = healthChecks;
        _notifications = notifications;
        _scopeProvider = scopeProvider;
        _profilingLogger = profilingLogger;
        _eventAggregator = eventAggregator;

        Period = healthChecksSettings.CurrentValue.Notification.Period;


        healthChecksSettings.OnChange(x =>
        {
            _healthChecksSettings = x;
            Period = x.Notification.Period;
        });
    }

    /// <inheritdoc/>
    public async Task ExecuteAsync()
    {
        if (_healthChecksSettings.Notification.Enabled == false)
        {
            return;
        }

        using (_profilingLogger.DebugDuration<HealthCheckNotifierJob>("Health checks executing", "Health checks complete"))
        {
            HealthCheckResults results;

            // Ensure we use an explicit scope since we are running on a background thread and plugin health
            // checks can be making service/database calls so we want to ensure the CallContext/Ambient scope
            // isn't used since that can be problematic.
            await using (ICoreScope scope = _scopeProvider.CreateCoreScope(autoComplete: true))
            {
                // Don't notify for any checks that are disabled, nor for any disabled just for notifications.
                Guid[] disabledCheckIds = _healthChecksSettings.Notification.DisabledChecks
                    .Select(x => x.Id)
                    .Union(_healthChecksSettings.DisabledChecks
                        .Select(x => x.Id))
                    .Distinct()
                    .ToArray();

                IEnumerable<HealthCheck> checks = _healthChecks
                    .Where(x => disabledCheckIds.Contains(x.Id) == false);

                results = await HealthCheckResults.Create(checks);
                results.LogResults();
            }

            // Published and sent once the checks' transaction has ended: handlers write (for example, webhook
            // requests) and sending can be slow, so neither should run inside a transaction that has already read.
            await _eventAggregator.PublishAsync(new HealthCheckCompletedNotification(results));

            // Send using registered notification methods that are enabled.
            foreach (IHealthCheckNotificationMethod notificationMethod in _notifications.Where(x => x.Enabled))
            {
                await notificationMethod.SendAsync(results);
            }
        }
    }
}
