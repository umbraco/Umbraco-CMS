using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_17_10_0;

/// <summary>
/// Adds a random environment identifier to the key/value store, unless one already exists.
/// </summary>
public class AddEnvironmentIdentifier : AsyncMigrationBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AddEnvironmentIdentifier"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    public AddEnvironmentIdentifier(IMigrationContext context)
        : base(context)
    {
    }

    /// <inheritdoc />
    protected override Task MigrateAsync()
    {
        Sql<ISqlContext> sql = Database.SqlContext.Sql()
            .Select<KeyValueDto>()
            .From<KeyValueDto>()
            .Where<KeyValueDto>(x => x.Key == Constants.Telemetry.EnvironmentIdentifierKey);

        KeyValueDto? environmentIdentifier = Database.Fetch<KeyValueDto>(sql).FirstOrDefault();

        if (environmentIdentifier is null)
        {
            Database.Insert(
                Constants.DatabaseSchema.Tables.KeyValue,
                "key",
                false,
                new KeyValueDto
                {
                    Key = Constants.Telemetry.EnvironmentIdentifierKey,
                    Value = Guid.NewGuid().ToString(),
                    UpdateDate = DateTime.UtcNow,
                });
        }

        return Task.CompletedTask;
    }
}
