using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_20_0_0;

/// <summary>
///     Adds the <c>versionCleanupPolicy</c> column to the <c>cmsContentType</c> table.
/// </summary>
public class AddVersionCleanupPolicyToContentType : AsyncMigrationBase
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="AddVersionCleanupPolicyToContentType"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    public AddVersionCleanupPolicyToContentType(IMigrationContext context)
        : base(context)
    {
    }

    /// <inheritdoc />
    protected override Task MigrateAsync()
    {
        if (ColumnExists(Constants.DatabaseSchema.Tables.ContentType, ContentTypeDto.VersionCleanupPolicyColumnName))
        {
            return Task.CompletedTask;
        }

        AddColumn<ContentTypeDto>(Constants.DatabaseSchema.Tables.ContentType, ContentTypeDto.VersionCleanupPolicyColumnName);
        return Task.CompletedTask;
    }
}
