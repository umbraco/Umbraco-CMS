# OpenAPI and Serialization

[← Umbraco.Cms.Api.Common](../CLAUDE.md)

## Virtual Handlers for Extensibility

Handlers are intentionally virtual to allow consuming APIs to override:

```csharp
// NOTE: Left unsealed on purpose, so it is extendable.
public class SchemaIdHandler : ISchemaIdHandler
{
    public virtual bool CanHandle(Type type) { }
    public virtual string Handle(Type type) { }
}
```

**Why**: Management and Delivery APIs can customize schema/operation ID generation.

### Why Virtual Handlers?

**Decision**: Make `SchemaIdHandler`, `OperationIdHandler`, etc. virtual.

**Why**: Management API and Delivery API have different schema ID requirements. Virtual methods allow override without rewriting the entire handler.

**Example**: Management API might prefix all schemas with "Management", Delivery API with "Delivery".

## Schema IDs

### Schema ID Sanitization (OpenApi/SchemaIdHandler.cs:24-29, 32)

```csharp
// Add "Model" suffix to avoid TypeScript name clashes (lines 24-29)
if (name.EndsWith("Model") == false)
{
    // because some models names clash with common classes in TypeScript (i.e. Document),
    // we need to add a "Model" postfix to all models
    name = $"{name}Model";
}

// Remove invalid characters to prevent OpenAPI generation errors (line 32)
return Regex.Replace(name, @"[^\w]", string.Empty);
```

### Schema ID Collisions with TypeScript

**Issue**: Type names like `Document` clash with TypeScript built-ins.

**Solution**: Add "Model" suffix (OpenApi/SchemaIdHandler.cs:24-29)

### Generic Type Handling

**Issue**: `PagedViewModel<T>` needs flattened schema name.

**Solution** (OpenApi/SchemaIdHandler.cs:41-50):
```csharp
private string HandleGenerics(string name, Type type)
{
    if (!type.IsGenericType)
        return name;

    // use attribute custom name or append the generic type names
    // turns "PagedViewModel<RelationItemViewModel>" into "PagedRelationItem"
    return $"{name}{string.Join(string.Empty, type.GenericTypeArguments.Select(SanitizedTypeName))}";
}
```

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

### Adding a Custom OpenAPI Handler

1. **Implement interface**:
   ```csharp
   public class MySchemaIdHandler : SchemaIdHandler
   {
       public override bool CanHandle(Type type)
           => type.Namespace?.StartsWith("MyProject") is true;

       public override string Handle(Type type)
           => $"My{base.Handle(type)}";
   }
   ```

2. **Register in consuming API**:
   ```csharp
   builder.Services.AddSingleton<ISchemaIdHandler, MySchemaIdHandler>();
   ```

**Note**: The selectors take the **first** registered handler that can handle the input
(`FirstOrDefault`), and `AddUmbracoApiOpenApiUI()` registers the built-in handlers before any
consuming API composes. A handler added with `AddSingleton` therefore never wins against a built-in
one that also matches — insert it ahead of them (`builder.Services.Insert(0, ...)`) if it needs to
take precedence.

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

**Swashbuckle**:
- OpenAPI 3.0 document generation
- Custom filters: `EnumSchemaFilter`, `MimeTypeDocumentFilter`, `RemoveSecuritySchemesDocumentFilter`

**Asp.Versioning**:
- API versioning via `ApiVersion` attribute
- API explorer integration for multi-version Swagger docs
