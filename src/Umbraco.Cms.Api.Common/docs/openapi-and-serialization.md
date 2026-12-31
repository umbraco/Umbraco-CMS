# OpenAPI and Serialization

[← Umbraco.Cms.Api.Common](../CLAUDE.md)

## Per-Document Transformer Scoping

With Microsoft.AspNetCore.OpenApi, transformers are configured per OpenAPI document. This means custom transformers only apply to the documents they're registered with, not globally. Each API (Management, Delivery) configures its own transformers via `ConfigureUmbracoOpenApiOptionsBase` subclasses.

## Schema IDs

### Schema ID Generation (OpenApi/UmbracoSchemaIdGenerator.cs)

Static utility class that generates OpenAPI schema IDs following Umbraco's naming conventions:

```csharp
// Add "Model" suffix to avoid TypeScript name clashes
if (name.EndsWith("Model") == false)
{
    // because some models names clash with common classes in TypeScript (i.e. Document),
    // we need to add a "Model" postfix to all models
    name = $"{name}Model";
}

// Remove invalid characters to prevent OpenAPI generation errors
return Regex.Replace(name, @"[^\w]", string.Empty);
```

### Schema ID Collisions with TypeScript

**Issue**: Type names like `Document` clash with TypeScript built-ins.

**Solution**: `UmbracoSchemaIdGenerator` adds "Model" suffix to all schema names.

### Generic Type Handling

**Issue**: `PagedViewModel<T>` needs flattened schema name.

**Solution**: `UmbracoSchemaIdGenerator.Generate()` flattens generic types:
- `PagedViewModel<RelationItemViewModel>` becomes `PagedRelationItemModel`

## Polymorphic Deserialization

### Polymorphic Deserialization (Serialization/UmbracoJsonTypeInfoResolver.cs:29-35)

```csharp
// IMPORTANT: do NOT return an empty enumerable here. it will cause nullability to fail on reference
// properties, because "$ref" does not mix and match well with "nullable" in OpenAPI.
if (type.IsInterface is false)
{
    return new[] { type };
}
```

**Why**: Interfaces must return concrete types to avoid OpenAPI schema conflicts.

### Polymorphic Deserialization Requires `$type`

**Issue**: Deserializing to an interface without `$type` discriminator fails.

**Handled in** (Json/NamedSystemTextJsonInputFormatter.cs:24-29):
```csharp
catch (NotSupportedException exception)
{
    // This happens when trying to deserialize to an interface, without sending the $type as part of the request
    context.ModelState.TryAddModelException(string.Empty, new InputFormatterException(exception.Message, exception));
    return await InputFormatterResult.FailureAsync();
}
```

**Solution**: Clients must include `$type` property for interface types, or use concrete types.

### Performance: Subtype Caching

**Why**: Cache discovered subtypes (UmbracoJsonTypeInfoResolver.cs:14) to avoid expensive reflection calls

## Extending This Library

### Adding Custom OpenAPI Transformers

OpenAPI transformers are scoped per-document. To customize a document, implement `IOpenApiDocumentTransformer`, `IOpenApiOperationTransformer`, or `IOpenApiSchemaTransformer` and register with your OpenAPI options.

For schema ID generation, use the static `UmbracoSchemaIdGenerator.Generate(Type)` method.

### Customizing Problem Details

```csharp
var problemDetails = new ProblemDetailsBuilder()
    .WithTitle("Validation Failed")
    .WithDetail("The request contains errors")
    .WithType("ValidationError")
    .WithOperationStatus(MyOperationStatus.ValidationFailed)
    .WithRequestModelErrors(errors)
    .Build();

return BadRequest(problemDetails);
```

## Known Limitations

1. **Polymorphic Deserialization**:
   - Requires `$type` discriminator in JSON for interfaces
   - Only discovers types in Umbraco namespaces
   - Not all .NET types are discoverable

2. **OpenAPI Schema Generation**:
   - Generic types are flattened (e.g., `PagedViewModel<T>` → `PagedTModel`)
   - Type names may need "Model" suffix to avoid clashes

OpenIddict limitations are in [OpenIddict Authentication](openiddict-authentication.md#openiddict-multi-server).

## External Dependencies

**Microsoft.AspNetCore.OpenApi**:
- OpenAPI 3.1.1 document generation
- Custom transformers: `SchemaIdTransformer`, `OperationIdTransformer`, `MimeTypeDocumentTransformer`, `ServerTransformer`

**Swashbuckle.AspNetCore.SwaggerUI**:
- Swagger UI for browsing and testing API endpoints
- Accessed at `/umbraco/openapi/`

**Asp.Versioning**:
- API versioning via `ApiVersion` attribute
- API explorer integration for multi-version Swagger docs
