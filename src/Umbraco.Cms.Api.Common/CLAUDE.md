# Umbraco.Cms.Api.Common

[← Repository root](../../CLAUDE.md)

Shared infrastructure for Umbraco CMS REST APIs ([Management](../Umbraco.Cms.Api.Management/CLAUDE.md) and [Delivery](../Umbraco.Cms.Api.Delivery/CLAUDE.md)).

**Type**: Class Library (NuGet Package)
**Target Framework**: .NET 10.0
**Purpose**: Common API infrastructure - OpenAPI/Swagger, JSON serialization, OpenIddict authentication, problem details

**This library is the foundation for all Umbraco CMS REST APIs. Focus on OpenAPI customization, authentication configuration, and polymorphic serialization when working here.**

---

## Read Before Acting

| Before you... | Read or use |
|---|---|
| Change schema ID or operation ID generation, or add a custom OpenAPI transformer | [docs/openapi-and-serialization.md](docs/openapi-and-serialization.md) |
| Change polymorphic JSON serialization or deserialization | [docs/openapi-and-serialization.md: Polymorphic Deserialization](docs/openapi-and-serialization.md#polymorphic-deserialization) |
| Build an error response | [docs/openapi-and-serialization.md: Customizing Problem Details](docs/openapi-and-serialization.md#customizing-problem-details) |
| Work on authentication, tokens, cookies, or multi-server auth | [docs/openiddict-authentication.md](docs/openiddict-authentication.md) |
| Change what the generated Management API document contains | [Management API: Updating `OpenApi.json`](../Umbraco.Cms.Api.Management/CLAUDE.md#updating-openapijson) |

---

## Rules

- **Transformers are per document.** A transformer applies only to the OpenAPI documents it is registered with; each API configures its own in a `ConfigureUmbracoOpenApiOptionsBase` subclass. See [Per-Document Transformer Scoping](docs/openapi-and-serialization.md#per-document-transformer-scoping).
- **HTTPS**: `DisableTransportSecurityRequirement` for local dev only (ConfigureOpenIddict.cs:14). **Warning**: Never disable in production.

### Usage Pattern

Consuming APIs call `builder.AddUmbracoOpenApi().AddUmbracoOpenIddict()`

---

## Project Structure (46 files)

```
Umbraco.Cms.Api.Common/
├── OpenApi/                    # OpenAPI transformers and schema generators
│   ├── UmbracoSchemaIdGenerator.cs         # Generates schema IDs (e.g., "PagedUserModel")
│   ├── UmbracoOperationIdTransformer.cs    # Generates operation IDs
│   ├── SortTagsAndPathsTransformer.cs      # Sorts OpenAPI tags and paths
│   ├── TagActionsByGroupNameTransformer.cs # Tags operations by controller group
│   ├── FixFileReturnTypesTransformer.cs    # Fixes file return type schemas
│   ├── RequireNonNullablePropertiesSchemaTransformer.cs # Schema nullability
│   └── OpenApiRouteTemplatePipelineFilter.cs # Adds OpenAPI endpoints
├── Serialization/              # JSON type resolution
│   └── UmbracoJsonTypeInfoResolver.cs
├── Configuration/              # Options configuration
│   ├── ConfigureUmbracoOpenApiOptionsBase.cs
│   └── ConfigureOpenIddict.cs
├── DependencyInjection/        # Service registration
│   ├── UmbracoBuilderApiExtensions.cs
│   └── UmbracoBuilderAuthExtensions.cs
├── Builders/                   # RFC 7807 problem details
│   └── ProblemDetailsBuilder.cs
├── ViewModels/Pagination/      # Common DTOs
└── Security/                   # Auth paths and handlers
```

### Key Technologies

- **ASP.NET Core** - Web framework
- **Microsoft.AspNetCore.OpenApi** - OpenAPI document generation
- **Swashbuckle.AspNetCore.SwaggerUI** - Swagger UI for browsing API documentation
- **OpenIddict** - OAuth 2.0/OpenID Connect authentication
- **Asp.Versioning** - API versioning
- **System.Text.Json** - Polymorphic JSON serialization

### Dependencies

- `Umbraco.Core` - Domain models and service contracts
- `Umbraco.Web.Common` - Web functionality

### Design Patterns

1. **Builder Pattern** - `ProblemDetailsBuilder` for fluent error responses
2. **Options Pattern** - All configuration via `IConfigureOptions<T>`

### Key Classes

| Class | Purpose | File |
|-------|---------|------|
| `ProblemDetailsBuilder` | Build RFC 7807 error responses | Builders/ProblemDetailsBuilder.cs |
| `UmbracoSchemaIdGenerator` | Generate OpenAPI schema IDs | OpenApi/UmbracoSchemaIdGenerator.cs |
| `UmbracoOperationIdTransformer` | Generate operation IDs | OpenApi/UmbracoOperationIdTransformer.cs |
| `UmbracoJsonTypeInfoResolver` | Polymorphic JSON serialization | Serialization/UmbracoJsonTypeInfoResolver.cs |
| `UmbracoBuilderAuthExtensions` | Configure OpenIddict | DependencyInjection/UmbracoBuilderAuthExtensions.cs |
| `HideBackOfficeTokensHandler` | Secure cookie-based token storage | DependencyInjection/HideBackOfficeTokensHandler.cs |
| `PagedViewModel<T>` | Generic pagination model | ViewModels/Pagination/PagedViewModel.cs |

### Important Files

- `Umbraco.Cms.Api.Common.csproj` - Project dependencies
- `DependencyInjection/UmbracoBuilderApiExtensions.cs` - OpenAPI registration (line 12-31)
- `DependencyInjection/UmbracoBuilderAuthExtensions.cs` - OpenIddict setup (line 20-183)
- `Security/Paths.cs` - API endpoint path constants

---

## Testing

**Location**: No direct tests - tested via integration tests in consuming APIs

**How to test changes**:
```bash
# Run integration tests that exercise this library
dotnet test tests/Umbraco.Tests.Integration/

# Verify OpenAPI generation
# 1. Run the application: dotnet run --project src/Umbraco.Web.UI
# 2. Navigate to /umbraco/openapi/ for Swagger UI
# 3. Check schema IDs and operation IDs
# OpenAPI JSON documents available at:
#   - /umbraco/openapi/management.json (Management API)
#   - /umbraco/openapi/delivery.json (Delivery API)
```

**Focus areas when testing**:
- OpenAPI document generation (schema IDs, operation IDs)
- Polymorphic JSON serialization/deserialization
- OpenIddict authentication flow
- Problem details formatting

---

## Docs

| Doc | Covers |
|---|---|
| [docs/openapi-and-serialization.md](docs/openapi-and-serialization.md) | Per-document transformers, schema ID generation, generic type naming, polymorphic `$type` deserialization, custom transformers, problem details, Microsoft.AspNetCore.OpenApi, Swagger UI and Asp.Versioning |
| [docs/openiddict-authentication.md](docs/openiddict-authentication.md) | Reference tokens, token lifetime, PKCE, secure cookie-based token storage, multi-server requirements |

## Getting Help

- **Core patterns**: [Umbraco.Core](../Umbraco.Core/CLAUDE.md) - Core contracts and patterns
- **Official docs**: https://docs.umbraco.com/
- **OpenIddict docs**: https://documentation.openiddict.com/
