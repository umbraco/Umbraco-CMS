using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Extensions;
using Umbraco.Cms.Infrastructure.Migrations.Install;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;
using Umbraco.Cms.Infrastructure.Persistence;

namespace Umbraco.Cms.Infrastructure.Install;

/// <summary>
///     Handles <see cref="RuntimePremigrationsUpgradeNotification" /> to execute the unattended Umbraco upgrader
///     or the unattended Package migrations runner.
/// </summary>
public class PremigrationUpgrader : INotificationAsyncHandler<RuntimePremigrationsUpgradeNotification>
{
    private readonly DatabaseBuilder _databaseBuilder;
    private readonly IProfilingLogger _profilingLogger;
    private readonly IRuntimeState _runtimeState;
    private readonly IUmbracoDatabaseFactory _umbracoDatabaseFactory;
    private readonly IKeyValueService _keyValueService;
    private readonly IOptions<RuntimeSettings> _runtimeSettings;
    private readonly Microsoft.Extensions.Logging.ILogger<PremigrationUpgrader> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PremigrationUpgrader"/> class.
    /// </summary>
    /// <param name="profilingLogger">Provides logging and profiling capabilities for the upgrade process.</param>
    /// <param name="databaseBuilder">Handles database schema creation and migration tasks.</param>
    /// <param name="runtimeState">Represents the current runtime state of the Umbraco application.</param>
    /// <param name="umbracoDatabaseFactory">Factory for creating Umbraco database connections.</param>
    /// <param name="keyValueService">Service for accessing and storing key-value pairs in the database.</param>
    [Obsolete("Please use the constructor with all parameters. Scheduled for removal in Umbraco 20.")]
    public PremigrationUpgrader(
        IProfilingLogger profilingLogger,
        DatabaseBuilder databaseBuilder,
        IRuntimeState runtimeState,
        IUmbracoDatabaseFactory umbracoDatabaseFactory,
        IKeyValueService keyValueService)
        : this(
            profilingLogger,
            databaseBuilder,
            runtimeState,
            umbracoDatabaseFactory,
            keyValueService,
            StaticServiceProvider.Instance.GetRequiredService<IOptions<RuntimeSettings>>(),
            StaticServiceProvider.Instance.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PremigrationUpgrader>>())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PremigrationUpgrader"/> class.
    /// </summary>
    /// <param name="profilingLogger">Provides logging and profiling capabilities for the upgrade process.</param>
    /// <param name="databaseBuilder">Handles database schema creation and migration tasks.</param>
    /// <param name="runtimeState">Represents the current runtime state of the Umbraco application.</param>
    /// <param name="umbracoDatabaseFactory">Factory for creating Umbraco database connections.</param>
    /// <param name="keyValueService">Service for accessing and storing key-value pairs in the database.</param>
    /// <param name="runtimeSettings">The runtime settings.</param>
    /// <param name="logger">The logger.</param>
    public PremigrationUpgrader(
        IProfilingLogger profilingLogger,
        DatabaseBuilder databaseBuilder,
        IRuntimeState runtimeState,
        IUmbracoDatabaseFactory umbracoDatabaseFactory,
        IKeyValueService keyValueService,
        IOptions<RuntimeSettings> runtimeSettings,
        Microsoft.Extensions.Logging.ILogger<PremigrationUpgrader> logger)
    {
        _profilingLogger = profilingLogger ?? throw new ArgumentNullException(nameof(profilingLogger));
        _databaseBuilder = databaseBuilder ?? throw new ArgumentNullException(nameof(databaseBuilder));
        _runtimeState = runtimeState ?? throw new ArgumentNullException(nameof(runtimeState));
        _umbracoDatabaseFactory = umbracoDatabaseFactory;
        _keyValueService = keyValueService;
        _runtimeSettings = runtimeSettings;
        _logger = logger;
    }

    /// <summary>
    /// Executes the premigration upgrade process during Umbraco runtime startup if required.
    /// Checks if the database is configured and Umbraco is installed, then runs any pending premigrations.
    /// </summary>
    /// <param name="notification">A notification object that will be updated with the result of the premigration upgrade.</param>
    /// <param name="cancellationToken">A cancellation token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task that represents the asynchronous premigration upgrade operation.</returns>
    public async Task HandleAsync(RuntimePremigrationsUpgradeNotification notification, CancellationToken cancellationToken)
    {
        // no connection string set
        if (_umbracoDatabaseFactory.Configured is false)
        {
            return;
        }

        if (_databaseBuilder.IsUmbracoInstalled() is false)
        {
            return;
        }

        var plan = new UmbracoPremigrationPlan();
        if (await HasMissingPremigrations(plan) is false)
        {
            return;
        }

        using (_profilingLogger.IsEnabled(LogLevel.Verbose) is false ? null : _profilingLogger.TraceDuration<UnattendedUpgrader>("Starting premigration upgrade.", "Unattended premigration completed."))
        {
            DatabaseBuilder.Result? result = await _databaseBuilder.UpgradeSchemaAndDataAsync(plan).ConfigureAwait(false);
            if (result?.Success is false)
            {
                var innerException = new IOException("An error occurred while running the premigration upgrade.\n" + result.Message);
                _runtimeState.Configure(RuntimeLevel.BootFailed, RuntimeLevelReason.BootFailedOnException, innerException);
            }

            notification.UpgradeResult = RuntimePremigrationsUpgradeNotification.PremigrationUpgradeResult.CoreUpgradeComplete;
        }
    }

    private async Task<bool> HasMissingPremigrations(UmbracoPremigrationPlan umbracoPremigrationPlan)
    {
        var premigrationState = await _keyValueService.GetValueAsync(Constants.Conventions.Migrations.UmbracoUpgradePlanPremigrationsKey);

        if (umbracoPremigrationPlan.FinalState == premigrationState)
        {
            return false;
        }

        return _runtimeSettings.Value.MigrationBehavior.ShouldMigrate(umbracoPremigrationPlan, premigrationState, _logger);
    }
}
