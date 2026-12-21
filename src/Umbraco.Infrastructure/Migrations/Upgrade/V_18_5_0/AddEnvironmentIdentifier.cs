namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_18_5_0;

/// <summary>
/// Re-applies the <see cref="V_17_10_0.AddEnvironmentIdentifier"/> migration for sites upgrading
/// from an 18.0 to 18.4 release.
/// </summary>
/// <remarks>
/// The original migration was added for 17.10 and merged up, so it sits earlier in the plan than the final 18.0
/// migration state, and sites already on 18.x would never run it. The identifier is only added when missing,
/// so sites that reached it through the 17.10 step keep their existing identifier.
/// </remarks>
public class AddEnvironmentIdentifier : V_17_10_0.AddEnvironmentIdentifier
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AddEnvironmentIdentifier"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    public AddEnvironmentIdentifier(IMigrationContext context)
        : base(context)
    {
    }
}
