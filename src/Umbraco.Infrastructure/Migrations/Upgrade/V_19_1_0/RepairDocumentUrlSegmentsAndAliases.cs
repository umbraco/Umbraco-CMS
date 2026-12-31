using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_19_1_0;

/// <summary>
/// Re-applies the <see cref="V_17_10_0.RepairDocumentUrlSegmentsAndAliases"/> migration for sites upgrading
/// from a 19.0 release.
/// </summary>
/// <remarks>
/// The original migration was added for 17.10 and merged up, so it sits earlier in the plan than the final 19.0
/// migration state, and sites already on 19.0 would never run it. The repair is requested only once per database,
/// so sites that reached it through the 17.10 or 18.5 step are not repaired again.
/// </remarks>
public class RepairDocumentUrlSegmentsAndAliases : V_17_10_0.RepairDocumentUrlSegmentsAndAliases
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RepairDocumentUrlSegmentsAndAliases"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    /// <param name="keyValueService">The key value service.</param>
    public RepairDocumentUrlSegmentsAndAliases(IMigrationContext context, IKeyValueService keyValueService)
        : base(context, keyValueService)
    {
    }
}
