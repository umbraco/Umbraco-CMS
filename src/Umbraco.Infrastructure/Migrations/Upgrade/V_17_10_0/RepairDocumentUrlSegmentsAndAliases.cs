using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_17_10_0;

/// <summary>
/// Requests a repair of the persisted document URL segments and URL aliases at the next start-up.
/// </summary>
/// <remarks>
/// URL segments and aliases used to be persisted after the content transaction had committed, so a write that failed,
/// or a process that stopped before it ran, left a committed document without its rows. The repair runs at start-up
/// rather than here, once all services are initialized: documents with missing URL segment rows are recomputed, and the
/// URL aliases, whose rebuild reads property data directly, are rebuilt in full.
/// The migration plans of later major versions include this step a second time, so that sites already on those versions
/// get the repair as well; the request is only made once per database, so a site that has already had it is not
/// repaired again.
/// </remarks>
public class RepairDocumentUrlSegmentsAndAliases : AsyncMigrationBase
{
    private readonly IKeyValueService _keyValueService;

    /// <summary>
    /// Initializes a new instance of the <see cref="RepairDocumentUrlSegmentsAndAliases"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    /// <param name="keyValueService">The key value service.</param>
    public RepairDocumentUrlSegmentsAndAliases(IMigrationContext context, IKeyValueService keyValueService)
        : base(context)
        => _keyValueService = keyValueService;

    /// <inheritdoc />
    protected override Task MigrateAsync()
    {
        if (_keyValueService.GetValue(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey) is not null)
        {
            return Task.CompletedTask;
        }

        _keyValueService.SetValue(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey, bool.TrueString);
        _keyValueService.SetValue(DocumentUrlAliasService.RebuildKey, string.Empty);
        return Task.CompletedTask;
    }
}
