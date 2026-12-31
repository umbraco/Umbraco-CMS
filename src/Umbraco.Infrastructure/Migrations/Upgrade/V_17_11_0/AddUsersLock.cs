using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_17_11_0;

/// <summary>
/// Adds the database lock used to serialize user and user group writes.
/// </summary>
/// <remarks>
/// This has to run as a pre-migration. Taking a lock whose row is missing throws, and logging in to the back office
/// saves the user, so the row must exist before an upgrade can be started from the back office.
/// </remarks>
public class AddUsersLock : AsyncMigrationBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AddUsersLock"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    public AddUsersLock(IMigrationContext context)
        : base(context)
    {
    }

    /// <inheritdoc />
    protected override Task MigrateAsync()
    {
        Sql<ISqlContext> sql = Database.SqlContext.Sql()
            .Select<LockDto>()
            .From<LockDto>()
            .Where<LockDto>(x => x.Id == Constants.Locks.Users);

        LockDto? usersLock = Database.Fetch<LockDto>(sql).FirstOrDefault();

        if (usersLock is null)
        {
            Database.Insert(Constants.DatabaseSchema.Tables.Lock, "id", false, new LockDto { Id = Constants.Locks.Users, Name = "Users" });
        }

        return Task.CompletedTask;
    }
}
