using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;

namespace Umbraco.Cms.Core.Telemetry;

/// <inheritdoc />
internal sealed class SiteIdentifierService : ISiteIdentifierService
{
    private readonly IConfigManipulator _configManipulator;
    private readonly ILogger<SiteIdentifierService> _logger;
    private readonly IKeyValueService _keyValueService;
    private readonly IServerRoleAccessor _serverRoleAccessor;
    private readonly ICoreScopeProvider _scopeProvider;
    private GlobalSettings _globalSettings;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SiteIdentifierService" /> class.
    /// </summary>
    /// <param name="optionsMonitor">The options monitor for global settings.</param>
    /// <param name="configManipulator">The configuration manipulator.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="keyValueService">The key/value service that stores the environment identifier.</param>
    /// <param name="serverRoleAccessor">The accessor for the role of the current server.</param>
    /// <param name="scopeProvider">The scope provider used to create the environment identifier under a lock.</param>
    public SiteIdentifierService(
        IOptionsMonitor<GlobalSettings> optionsMonitor,
        IConfigManipulator configManipulator,
        ILogger<SiteIdentifierService> logger,
        IKeyValueService keyValueService,
        IServerRoleAccessor serverRoleAccessor,
        ICoreScopeProvider scopeProvider)
    {
        _globalSettings = optionsMonitor.CurrentValue;
        optionsMonitor.OnChange(globalSettings => _globalSettings = globalSettings);
        _configManipulator = configManipulator;
        _logger = logger;
        _keyValueService = keyValueService;
        _serverRoleAccessor = serverRoleAccessor;
        _scopeProvider = scopeProvider;
    }

    /// <inheritdoc />
    public bool TryGetSiteIdentifier(out Guid siteIdentifier)
    {
        // Parse telemetry string as a GUID & verify its a GUID and not some random string
        // since users may have messed with or decided to empty the app setting or put in something random
        if (Guid.TryParse(_globalSettings.Id, out Guid parsedTelemetryId) is false
            || parsedTelemetryId == Guid.Empty)
        {
            siteIdentifier = Guid.Empty;
            return false;
        }

        siteIdentifier = parsedTelemetryId;
        return true;
    }

    /// <inheritdoc />
    public bool TryGetOrCreateSiteIdentifier(out Guid siteIdentifier)
    {
        if (TryGetSiteIdentifier(out Guid existingId))
        {
            siteIdentifier = existingId;
            return true;
        }

        if (TryCreateSiteIdentifier(out Guid createdId))
        {
            siteIdentifier = createdId;
            return true;
        }

        siteIdentifier = Guid.Empty;
        return false;
    }

    /// <inheritdoc />
    public bool TryCreateSiteIdentifier(out Guid createdGuid)
    {
        createdGuid = Guid.NewGuid();

        try
        {
            _configManipulator.SetGlobalIdAsync(createdGuid.ToString()).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Couldn't update config files with a telemetry site identifier");
            createdGuid = Guid.Empty;
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    public bool TryGetOrCreateEnvironmentIdentifier(out Guid environmentIdentifier)
    {
        string? storedValue;
        try
        {
            storedValue = _keyValueService.GetValue(Constants.Telemetry.EnvironmentIdentifierKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Couldn't read the environment identifier from the database");
            environmentIdentifier = Guid.Empty;
            return false;
        }

        if (Guid.TryParse(storedValue, out Guid existingId)
            && existingId != Guid.Empty)
        {
            environmentIdentifier = existingId;
            return true;
        }

        ServerRole serverRole = _serverRoleAccessor.CurrentServerRole;
        if (serverRole is not (ServerRole.Single or ServerRole.SchedulingPublisher))
        {
            _logger.LogWarning(
                "No environment identifier found. Only a {SingleRole} or {SchedulingPublisherRole} server creates one, and this server's role is {ServerRole}.",
                ServerRole.Single,
                ServerRole.SchedulingPublisher,
                serverRole);
            environmentIdentifier = Guid.Empty;
            return false;
        }

        Guid createdId;
        try
        {
            using ICoreScope scope = _scopeProvider.CreateCoreScope();
            scope.WriteLock(Constants.Locks.KeyValues);

            // Another server or thread may have created the identifier since it was read above.
            if (Guid.TryParse(_keyValueService.GetValue(Constants.Telemetry.EnvironmentIdentifierKey), out Guid lockedId)
                && lockedId != Guid.Empty)
            {
                scope.Complete();
                environmentIdentifier = lockedId;
                return true;
            }

            createdId = Guid.NewGuid();
            _keyValueService.SetValue(Constants.Telemetry.EnvironmentIdentifierKey, createdId.ToString());
            scope.Complete();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Couldn't store a new environment identifier in the database");
            environmentIdentifier = Guid.Empty;
            return false;
        }

        environmentIdentifier = createdId;
        return true;
    }
}
