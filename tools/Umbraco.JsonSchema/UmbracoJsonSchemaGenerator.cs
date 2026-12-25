using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Namotion.Reflection;
using NJsonSchema;
using NJsonSchema.Generation;
using NJsonSchema.Generation.TypeMappers;
using Umbraco.Cms.Core.Models;

/// <inheritdoc />
internal sealed class UmbracoJsonSchemaGenerator : JsonSchemaGenerator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UmbracoJsonSchemaGenerator" /> class.
    /// </summary>
    public UmbracoJsonSchemaGenerator()
        : base(new SystemTextJsonSchemaGeneratorSettings()
        {
            AlwaysAllowAdditionalObjectProperties = true,
            FlattenInheritanceHierarchy = true,
            IgnoreObsoleteProperties = true,
            ReflectionService = new UmbracoSystemTextJsonReflectionService(),
            TypeMappers =
            {
                new PrimitiveTypeMapper(typeof(CalendarDuration), schema =>
                {
                    schema.Type = JsonObjectType.String;
                    schema.Pattern = CalendarDuration.GetPattern();
                }),
            },
            SerializerOptions = new JsonSerializerOptions()
            {
                Converters = { new JsonStringEnumConverter() },
                IgnoreReadOnlyProperties = true,
            },
        })
    { }

    private static string DescribeCalendarDuration(CalendarDurationUnits units)
    {
        (CalendarDurationUnits Unit, string Text)[] all =
        [
            (CalendarDurationUnits.Years, "Y (years)"),
            (CalendarDurationUnits.Months, "M (months)"),
            (CalendarDurationUnits.Days, "D (days)"),
            (CalendarDurationUnits.Hours, "H (hours, after T)"),
            (CalendarDurationUnits.Minutes, "M (minutes, after T)"),
            (CalendarDurationUnits.Seconds, "S (seconds, after T)"),
            (CalendarDurationUnits.Weeks, "W (weeks, not combined with other units)"),
        ];

        return $"An ISO 8601 duration: P followed by whole numbers with their unit, in this order: {string.Join(", ", all.Where(x => units.HasFlag(x.Unit)).Select(x => x.Text))}. Use P0D for zero.";
    }

    /// <inheritdoc />
    private sealed class UmbracoSystemTextJsonReflectionService : SystemTextJsonReflectionService
    {
        /// <inheritdoc />
        public override void GenerateProperties(JsonSchema schema, ContextualType contextualType, SystemTextJsonSchemaGeneratorSettings settings, JsonSchemaGenerator schemaGenerator, JsonSchemaResolver schemaResolver)
        {
            // Populate schema properties
            base.GenerateProperties(schema, contextualType, settings, schemaGenerator, schemaResolver);

            DescribeCalendarDurations(schema, contextualType, settings);

            if (settings.SerializerOptions.IgnoreReadOnlyProperties)
            {
                // Remove read-only properties (because this is not implemented by the base class)
                foreach (ContextualPropertyInfo property in contextualType.Properties)
                {
                    if (property.CanWrite is false)
                    {
                        string propertyName = GetPropertyName(property, settings);

                        schema.Properties.Remove(propertyName);
                    }
                }
            }
        }

        private void DescribeCalendarDurations(JsonSchema schema, ContextualType contextualType, SystemTextJsonSchemaGeneratorSettings settings)
        {
            foreach (ContextualPropertyInfo property in contextualType.Properties)
            {
                if ((Nullable.GetUnderlyingType(property.PropertyType.Type) ?? property.PropertyType.Type) == typeof(CalendarDuration)
                    && schema.Properties.TryGetValue(GetPropertyName(property, settings), out JsonSchemaProperty? propertySchema))
                {
                    CalendarDurationUnits units = property.PropertyInfo.GetCustomAttribute<CalendarDurationUnitsAttribute>()?.AllowedUnits ?? CalendarDurationUnits.All;
                    propertySchema.Pattern = CalendarDuration.GetPattern(units);
                    propertySchema.Description = $"{propertySchema.Description?.TrimEnd()} {DescribeCalendarDuration(units)}".TrimStart();
                }
            }
        }
    }
}
