// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Text.Json;
using System.Text.Json.Nodes;
using Umbraco.Cms.Core.IO;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.PropertyEditors;

/// <summary>
///     Represents the configuration editor for the listview value editor.
/// </summary>
public class ListViewConfigurationEditor : ConfigurationEditor<ListViewConfiguration>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ListViewConfigurationEditor"/> class.
    /// </summary>
    /// <param name="ioHelper">The IO helper.</param>
    public ListViewConfigurationEditor(IIOHelper ioHelper)
        : base(ioHelper)
    {
    }

    /// <inheritdoc />
    /// <remarks>
    ///     Resolves the configured "order by" value to the alias of the column it refers to, so the
    ///     configuration editor matches it to an option.
    ///     Configurations saved by earlier versions may hold the alias in another case, or <c>owner</c>
    ///     for the <c>creator</c> column. See #24545.
    /// </remarks>
    public override IDictionary<string, object> ToConfigurationEditor(IDictionary<string, object> configuration)
    {
        const string OrderByKey = "orderBy";

        IDictionary<string, object> result = base.ToConfigurationEditor(configuration);

        // Nothing to resolve when no "order by" value is configured.
        if (result.TryGetValue(OrderByKey, out var orderByValue) is false
            || orderByValue is not string orderBy
            || string.IsNullOrWhiteSpace(orderBy))
        {
            return result;
        }

        // The collection can be ordered by name, which is always available, or by any of its configured columns.
        var aliases = new List<string> { "name" };
        aliases.AddRange(GetIncludedPropertyAliases(result));

        // Match the configured value to one of those aliases ignoring case, falling back from the legacy
        // "owner" alias to the "creator" column that replaced it.
        var resolvedAlias = aliases.FirstOrDefault(alias => alias.InvariantEquals(orderBy));
        if (resolvedAlias is null && orderBy.InvariantEquals("owner"))
        {
            resolvedAlias = aliases.FirstOrDefault(alias => alias.InvariantEquals("creator"));
        }

        // Leave the configuration as it is when the value already matches exactly, or matches no column at all.
        if (resolvedAlias is null || resolvedAlias == orderBy)
        {
            return result;
        }

        // Return a copy, so the configuration held by the data type, and persisted from it, is not modified.
        return new Dictionary<string, object>(result) { [OrderByKey] = resolvedAlias };
    }

    private static IEnumerable<string> GetIncludedPropertyAliases(IDictionary<string, object> configuration)
    {
        const string IncludePropertiesKey = "includeProperties";

        // Columns read from the database are JSON nodes, but configuration set through the Management API or in code
        // holds other types, such as JsonElement or dictionaries, so convert to JSON to read each column's alias the same way.
        if (configuration.TryGetValue(IncludePropertiesKey, out var includeProperties) is false
            || JsonSerializer.SerializeToNode(includeProperties) is not JsonArray properties)
        {
            return [];
        }

        return properties
            .Select(property => property is JsonObject propertyObject
                                && propertyObject.TryGetPropertyValue("alias", out JsonNode? alias)
                                && alias is JsonValue aliasValue
                                && aliasValue.TryGetValue(out string? aliasString)
                ? aliasString
                : null)
            .WhereNotNull();
    }
}
