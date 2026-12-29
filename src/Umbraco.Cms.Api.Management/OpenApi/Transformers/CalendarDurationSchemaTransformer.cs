using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Api.Management.OpenApi.Transformers;

/// <summary>
/// Gives string properties that are validated as calendar durations the pattern for their allowed units.
/// </summary>
/// <remarks>
/// The JSON Schema <c>duration</c> format isn't used, because its grammar doesn't allow skipping a unit, as in <c>P1Y10D</c>.
/// </remarks>
internal sealed class CalendarDurationSchemaTransformer : IOpenApiSchemaTransformer
{
    /// <inheritdoc />
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.JsonPropertyInfo?.AttributeProvider?.GetCustomAttributes(typeof(CalendarDurationUnitsAttribute), inherit: true).FirstOrDefault() is CalendarDurationUnitsAttribute attribute)
        {
            schema.Pattern = CalendarDuration.GetPattern(attribute.AllowedUnits);
        }

        return Task.CompletedTask;
    }
}
