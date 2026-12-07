using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Umbraco.Cms.Api.Delivery.Controllers.Dictionary;
using Umbraco.Cms.Core;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Delivery.OpenApi.Transformers;

/// <summary>
/// Transforms OpenAPI operations for the Dictionary API, documenting the header that selects the culture.
/// </summary>
internal sealed class DictionaryApiTransformer : IOpenApiOperationTransformer
{
    /// <inheritdoc/>
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (context.Description.ActionDescriptor is not ControllerActionDescriptor description
            || description.ControllerTypeInfo.Implements<DictionaryApiControllerBase>() is false)
        {
            return Task.CompletedTask;
        }

        operation.Parameters ??= new List<IOpenApiParameter>();
        operation.Parameters.Add(
            new OpenApiParameter
            {
                Name = Constants.DeliveryApi.HeaderNames.AcceptLanguage,
                In = ParameterLocation.Header,
                Required = false,
                Description = "Defines the language of the translations to return. The default language is used when omitted.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
                Examples = new Dictionary<string, IOpenApiExample>
                {
                    { "Default", new OpenApiExample { Value = string.Empty } },
                    { "English culture", new OpenApiExample { Value = "en-us" } },
                },
            });

        return Task.CompletedTask;
    }
}
