using Umbraco.Cms.Persistence.EFCore.Migrations;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_19_1_0;

/// <summary>
/// Adds an index on the creation date of the OpenIddict tokens table.
/// </summary>
/// <remarks>
/// The OpenIddict token prune query filters on the creation date. Without this index, the prune reads the full
/// tokens table, which can time out on large tables (see https://github.com/umbraco/Umbraco-CMS/issues/25146).
/// </remarks>
public class AddOpenIddictTokenCreationDateIndex : AsyncMigrationBase
{
    private readonly IEFCoreMigrationExecutor _efCoreMigrationExecutor;

    /// <summary>
    /// Initializes a new instance of the <see cref="AddOpenIddictTokenCreationDateIndex"/> class.
    /// </summary>
    /// <param name="context">The migration context used for managing the migration process.</param>
    /// <param name="efCoreMigrationExecutor">The executor responsible for running EF Core migrations.</param>
    public AddOpenIddictTokenCreationDateIndex(IMigrationContext context, IEFCoreMigrationExecutor efCoreMigrationExecutor)
        : base(context)
    {
        _efCoreMigrationExecutor = efCoreMigrationExecutor;
    }

    /// <inheritdoc />
    protected override async Task MigrateAsync()
    {
        await _efCoreMigrationExecutor.ExecuteSingleMigrationAsync(EFCoreMigration.AddOpenIddictTokenCreationDateIndex);
    }
}
