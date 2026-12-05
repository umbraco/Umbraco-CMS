// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Infrastructure.Persistence.Dtos;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_17_10_0;

/// <summary>
/// Adds an index on the Email column of the cmsMember table, so looking up a member by email (as done when a member
/// is created or signs in) no longer needs to scan the whole table.
/// </summary>
public class AddEmailIndexForMember : AsyncMigrationBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AddEmailIndexForMember"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    public AddEmailIndexForMember(IMigrationContext context)
        : base(context)
    {
    }

    /// <inheritdoc/>
    protected override Task MigrateAsync()
    {
        if (IndexExists(MemberDto.EmailIndexName))
        {
            return Task.CompletedTask;
        }

        // Give scope for the migration to complete within the command timeout, which may be necessary on large datasets.
        EnsureLongCommandTimeout(Database);

        // Create the index from the definition on MemberDto, so it matches a fresh install exactly.
        CreateIndex<MemberDto>(MemberDto.EmailIndexName);

        return Task.CompletedTask;
    }
}
