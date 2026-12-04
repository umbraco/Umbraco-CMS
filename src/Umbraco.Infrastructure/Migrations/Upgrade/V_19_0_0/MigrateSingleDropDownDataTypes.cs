using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_19_0_0;

/// <summary>
/// Moves each dropdown data type that was configured to hold a single value onto the single dropdown editor, and
/// drops the configuration value that used to select it.
/// </summary>
/// <remarks>
/// <para>
/// There is now one dropdown editor per number of values it holds, so that the type a dropdown property yields
/// follows from the editor rather than from the configuration of the data type it is used through. Dropdowns holding
/// any number of values stay on <c>Umbraco.DropDown.Flexible</c> and only lose the redundant configuration value.
/// </para>
/// <para>
/// The stored values are left as they are: both editors read the same JSON array, and the single dropdown takes the
/// first value of one holding several.
/// </para>
/// <para>
/// Updates the stored data types directly, so the change does not depend on the configuration being valid for the
/// current version.
/// </para>
/// </remarks>
public class MigrateSingleDropDownDataTypes : AsyncMigrationBase
{
    private const string MultipleConfigurationKey = "multiple";
    private const string SingleDropDownEditorUiAlias = "Umb.PropertyEditorUi.Dropdown.Single";

    /// <summary>
    /// Initializes a new instance of the <see cref="MigrateSingleDropDownDataTypes"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    /// <param name="dataTypeService">The service used to load and update data types.</param>
    /// <param name="propertyEditors">The property editors, used to resolve the single dropdown editor.</param>
    /// <param name="logger">The logger.</param>
    [Obsolete("Use the non-obsolete constructor instead. Scheduled for removal in Umbraco 22.")]
    public MigrateSingleDropDownDataTypes(
        IMigrationContext context,
        IDataTypeService dataTypeService,
        PropertyEditorCollection propertyEditors,
        ILogger<MigrateSingleDropDownDataTypes> logger)
        : this(context)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MigrateSingleDropDownDataTypes"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    [ActivatorUtilitiesConstructor]
    public MigrateSingleDropDownDataTypes(IMigrationContext context)
        : base(context)

        // The update bypasses the data type service, so make sure all caches are rebuilt afterwards.
        => RebuildCache = true;

    /// <inheritdoc/>
    protected override Task MigrateAsync()
    {
        List<DataTypeDto> dataTypeDtos = Database.Fetch<DataTypeDto>(
            Database.SqlContext.Sql()
                .Select<DataTypeDto>(r => r.Select(x => x.NodeDto))
                .From<DataTypeDto>()
                .InnerJoin<NodeDto>()
                .On<DataTypeDto, NodeDto>(left => left.NodeId, right => right.NodeId)
                .Where<DataTypeDto>(x => x.EditorAlias == Constants.PropertyEditors.Aliases.MultipleDropDown));

        foreach (DataTypeDto dataTypeDto in dataTypeDtos)
        {
            JsonObject? configuration;
            try
            {
                configuration = string.IsNullOrWhiteSpace(dataTypeDto.Configuration)
                    ? null
                    : JsonNode.Parse(dataTypeDto.Configuration) as JsonObject;
            }
            catch (JsonException exception)
            {
                Logger.LogWarning(
                    exception,
                    "Could not parse the configuration of data type {DataTypeName} ({DataTypeKey}); leaving it on {EditorAlias}.",
                    dataTypeDto.NodeDto.Text,
                    dataTypeDto.NodeDto.UniqueId,
                    dataTypeDto.EditorAlias);
                continue;
            }

            var holdsSingleValue = HoldsSingleValue(configuration);

            // The configuration value no longer selects anything, so it goes whether or not the editor changes.
            var configurationChanged = configuration?.Remove(MultipleConfigurationKey) ?? false;

            if (holdsSingleValue is false)
            {
                if (configurationChanged)
                {
                    Database.Execute(Database.SqlContext.Sql()
                        .Update<DataTypeDto>(u => u.Set(x => x.Configuration, configuration!.ToJsonString()))
                        .Where<DataTypeDto>(x => x.NodeId == dataTypeDto.NodeId));
                }

                continue;
            }

            var updatedConfiguration = configurationChanged ? configuration!.ToJsonString() : dataTypeDto.Configuration;
            Database.Execute(Database.SqlContext.Sql()
                .Update<DataTypeDto>(u => u
                    .Set(x => x.EditorAlias, Constants.PropertyEditors.Aliases.SingleDropDown)
                    .Set(x => x.EditorUiAlias, SingleDropDownEditorUiAlias)
                    .Set(x => x.Configuration, updatedConfiguration))
                .Where<DataTypeDto>(x => x.NodeId == dataTypeDto.NodeId));

            Logger.LogInformation(
                "Moved data type {DataTypeName} ({DataTypeKey}), configured to hold a single value, onto {EditorAlias}.",
                dataTypeDto.NodeDto.Text,
                dataTypeDto.NodeDto.UniqueId,
                Constants.PropertyEditors.Aliases.SingleDropDown);
        }

        return Task.CompletedTask;
    }

    private static bool HoldsSingleValue(JsonObject? configuration)
        => configuration is null
           || configuration.TryGetPropertyValue(MultipleConfigurationKey, out JsonNode? multiple) is false
           || multiple?.ToString() is not { Length: > 0 } configured
           || bool.TryParse(configured, out var holdsMultiple) is false
           || holdsMultiple is false;
}
