using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using NUnit.Framework;
using Umbraco.Cms.Api.Common.OpenApi;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Common.OpenApi;

[TestFixture]
public class MimeTypesTransformerTests
{
    private MimeTypesTransformer _transformer = null!;

    [SetUp]
    public void SetUp() => _transformer = new MimeTypesTransformer();

    [Test]
    public async Task TransformAsync_Removes_JsonEquivalent_MimeTypes_From_Responses()
    {
        // Arrange
        var operation = new OpenApiOperation
        {
            Responses = new OpenApiResponses
            {
                ["200"] = new OpenApiResponse
                {
                    Content = new Dictionary<string, IOpenApiMediaType>
                    {
                        ["application/json"] = new OpenApiMediaType(),
                        ["text/json"] = new OpenApiMediaType(),
                        ["application/*+json"] = new OpenApiMediaType(),
                        ["text/plain"] = new OpenApiMediaType(),
                    },
                },
            },
        };

        OpenApiOperationTransformerContext context = CreateContext();

        // Act
        await _transformer.TransformAsync(operation, context, CancellationToken.None);

        // Assert
        var response = (OpenApiResponse)operation.Responses!["200"];
        Assert.That(response.Content?.Count, Is.EqualTo(1));
        Assert.That(response.Content?.ContainsKey("application/json"), Is.True);
    }

    [Test]
    public async Task TransformAsync_Preserves_NonJsonEquivalent_MimeTypes_When_Json_Present()
    {
        // Arrange
        var operation = new OpenApiOperation
        {
            Responses = new OpenApiResponses
            {
                ["200"] = new OpenApiResponse
                {
                    Content = new Dictionary<string, IOpenApiMediaType>
                    {
                        ["application/json"] = new OpenApiMediaType(),
                        ["application/xml"] = new OpenApiMediaType(),
                        ["text/plain"] = new OpenApiMediaType(),
                    },
                },
            },
        };

        OpenApiOperationTransformerContext context = CreateContext();

        // Act
        await _transformer.TransformAsync(operation, context, CancellationToken.None);

        // Assert - text/plain is removed (JSON-equivalent), application/xml is kept
        var response = (OpenApiResponse)operation.Responses!["200"];
        Assert.That(response.Content?.Count, Is.EqualTo(2));
        Assert.That(response.Content?.ContainsKey("application/json"), Is.True);
        Assert.That(response.Content?.ContainsKey("application/xml"), Is.True);
    }

    [Test]
    public async Task TransformAsync_Removes_JsonEquivalent_MimeTypes_From_RequestBodies()
    {
        // Arrange
        var operation = new OpenApiOperation
        {
            RequestBody = new OpenApiRequestBody
            {
                Content = new Dictionary<string, IOpenApiMediaType>
                {
                    ["application/json"] = new OpenApiMediaType(),
                    ["text/json"] = new OpenApiMediaType(),
                    ["application/*+json"] = new OpenApiMediaType(),
                },
            },
        };

        OpenApiOperationTransformerContext context = CreateContext();

        // Act
        await _transformer.TransformAsync(operation, context, CancellationToken.None);

        // Assert
        var requestBody = (OpenApiRequestBody)operation.RequestBody!;
        Assert.That(requestBody.Content?.Count, Is.EqualTo(1));
        Assert.That(requestBody.Content?.ContainsKey("application/json"), Is.True);
    }

    [Test]
    public async Task TransformAsync_Preserves_All_MimeTypes_When_Json_Not_Present()
    {
        // Arrange
        var operation = new OpenApiOperation
        {
            Responses = new OpenApiResponses
            {
                ["200"] = new OpenApiResponse
                {
                    Content = new Dictionary<string, IOpenApiMediaType>
                    {
                        ["application/xml"] = new OpenApiMediaType(),
                        ["text/plain"] = new OpenApiMediaType(),
                    },
                },
            },
        };

        OpenApiOperationTransformerContext context = CreateContext();

        // Act
        await _transformer.TransformAsync(operation, context, CancellationToken.None);

        // Assert - All MIME types preserved when JSON is not present
        var response = (OpenApiResponse)operation.Responses!["200"];
        Assert.That(response.Content?.Count, Is.EqualTo(2));
        Assert.That(response.Content?.ContainsKey("application/xml"), Is.True);
        Assert.That(response.Content?.ContainsKey("text/plain"), Is.True);
    }

    [Test]
    public async Task TransformAsync_Handles_Null_Content()
    {
        // Arrange
        var operation = new OpenApiOperation
        {
            Responses = new OpenApiResponses
            {
                ["200"] = new OpenApiResponse { Content = null },
            },
        };

        OpenApiOperationTransformerContext context = CreateContext();

        // Act & Assert - should not throw
        await _transformer.TransformAsync(operation, context, CancellationToken.None);
    }

    [Test]
    public async Task TransformAsync_Handles_Null_RequestBody()
    {
        // Arrange
        var operation = new OpenApiOperation { RequestBody = null };

        OpenApiOperationTransformerContext context = CreateContext();

        // Act & Assert - should not throw
        await _transformer.TransformAsync(operation, context, CancellationToken.None);
    }

    [Test]
    public async Task TransformAsync_Handles_Null_Responses()
    {
        // Arrange
        var operation = new OpenApiOperation { Responses = null };

        OpenApiOperationTransformerContext context = CreateContext();

        // Act & Assert - should not throw
        await _transformer.TransformAsync(operation, context, CancellationToken.None);
    }

    [Test]
    public async Task TransformAsync_Keeps_Only_Consumes_ContentTypes_For_RequestBody()
    {
        // Arrange
        var operation = new OpenApiOperation
        {
            RequestBody = new OpenApiRequestBody
            {
                Content = new Dictionary<string, IOpenApiMediaType>
                {
                    ["application/json"] = new OpenApiMediaType(),
                    ["application/xml"] = new OpenApiMediaType(),
                    ["multipart/form-data"] = new OpenApiMediaType(),
                },
            },
        };

        OpenApiOperationTransformerContext context = CreateContext(new ConsumesAttribute("multipart/form-data"));

        // Act
        await _transformer.TransformAsync(operation, context, CancellationToken.None);

        // Assert
        var requestBody = (OpenApiRequestBody)operation.RequestBody!;
        Assert.That(requestBody.Content?.Count, Is.EqualTo(1));
        Assert.That(requestBody.Content?.ContainsKey("multipart/form-data"), Is.True);
    }

    [Test]
    public async Task TransformAsync_Consumes_With_Multiple_ContentTypes_Keeps_All_Declared()
    {
        // Arrange
        var operation = new OpenApiOperation
        {
            RequestBody = new OpenApiRequestBody
            {
                Content = new Dictionary<string, IOpenApiMediaType>
                {
                    ["application/json"] = new OpenApiMediaType(),
                    ["application/xml"] = new OpenApiMediaType(),
                    ["text/plain"] = new OpenApiMediaType(),
                },
            },
        };

        OpenApiOperationTransformerContext context = CreateContext(
            new ConsumesAttribute("application/json", "text/plain"));

        // Act
        await _transformer.TransformAsync(operation, context, CancellationToken.None);

        // Assert
        var requestBody = (OpenApiRequestBody)operation.RequestBody!;
        Assert.That(requestBody.Content?.Count, Is.EqualTo(2));
        Assert.That(requestBody.Content?.ContainsKey("application/json"), Is.True);
        Assert.That(requestBody.Content?.ContainsKey("text/plain"), Is.True);
    }

    [Test]
    public async Task TransformAsync_Consumes_Preserves_Schema_From_Existing_Entry()
    {
        // Arrange
        var existingSchema = new OpenApiSchema();
        var operation = new OpenApiOperation
        {
            RequestBody = new OpenApiRequestBody
            {
                Content = new Dictionary<string, IOpenApiMediaType>
                {
                    ["application/json"] = new OpenApiMediaType { Schema = existingSchema },
                },
            },
        };

        OpenApiOperationTransformerContext context = CreateContext(
            new ConsumesAttribute("multipart/form-data"));

        // Act
        await _transformer.TransformAsync(operation, context, CancellationToken.None);

        // Assert
        var requestBody = (OpenApiRequestBody)operation.RequestBody!;
        Assert.That(requestBody.Content?.Count, Is.EqualTo(1));
        Assert.That(requestBody.Content?.ContainsKey("multipart/form-data"), Is.True);
        Assert.That(requestBody.Content!["multipart/form-data"].Schema, Is.SameAs(existingSchema));
    }

    private static OpenApiOperationTransformerContext CreateContext(params object[] endpointMetadata) =>
        new()
        {
            Document = new OpenApiDocument(),
            Description = new ApiDescription
            {
                ActionDescriptor = new ActionDescriptor
                {
                    EndpointMetadata = endpointMetadata.ToList(),
                },
            },
            DocumentName = "test",
            ApplicationServices = null!,
        };
}
