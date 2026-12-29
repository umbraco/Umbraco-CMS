using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_17_0_0;

/// <summary>
/// Migrates data types based on the Umbraco.CheckBoxList property editor to store data in the text column without length restriction.
/// Also migrates the data for properties this property editor from the length restricted field (varcharValue - nvarchar(512)), to the
/// one without a restriction (textValue - nvarchar(max)).
/// </summary>
/// <remarks>
/// Updates the stored data types directly, so the change does not depend on the configuration being valid for the current version.
/// </remarks>
public class MigrateCheckboxListDataTypesAndPropertyData : AsyncMigrationBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MigrateCheckboxListDataTypesAndPropertyData"/> class.
    /// </summary>
    /// <param name="context">The migration context used to manage the migration process.</param>
    /// <param name="dataTypeService">The service used to access and manage data types.</param>
    [Obsolete("Use the non-obsolete constructor instead. Scheduled for removal in Umbraco 22.")]
    public MigrateCheckboxListDataTypesAndPropertyData(IMigrationContext context, IDataTypeService dataTypeService)
        : this(context)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MigrateCheckboxListDataTypesAndPropertyData"/> class.
    /// </summary>
    /// <param name="context">The migration context used to manage the migration process.</param>
    [ActivatorUtilitiesConstructor]
    public MigrateCheckboxListDataTypesAndPropertyData(IMigrationContext context)
        : base(context)

        // The update bypasses the data type service, so make sure all caches are rebuilt afterwards.
        => RebuildCache = true;

    /// <inheritdoc/>
    protected override async Task MigrateAsync()
    {
        Database.Execute(Database.SqlContext.Sql()
            .Update<DataTypeDto>(u => u.Set(x => x.DbType, nameof(ValueStorageType.Ntext)))
            .Where<DataTypeDto>(x => x.EditorAlias == Constants.PropertyEditors.Aliases.CheckBoxList));

        // Copy from varcharValue to textValue and set varcharValue to null for all property data stored using data types based on
        // the Umbraco.CheckBoxList property editor.
        string sql = $@"
UPDATE umbracoPropertyData
SET textValue = varcharValue, varcharValue = NULL
WHERE propertyTypeId IN (
	SELECT id
    FROM cmsPropertyType
	WHERE dataTypeId IN (
		SELECT nodeId
        FROM umbracoDataType
        WHERE propertyEditorAlias = '{Constants.PropertyEditors.Aliases.CheckBoxList}'
	)
)
AND varcharValue IS NOT NULL";
        await Database.ExecuteAsync(sql);
    }
}
