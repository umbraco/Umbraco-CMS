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
| Change schema ID or operation ID generation, or add a custom OpenAPI handler | [docs/openapi-and-serialization.md](docs/openapi-and-serialization.md) |
| Change polymorphic JSON serialization or deserialization | [docs/openapi-and-serialization.md: Polymorphic Deserialization](docs/openapi-and-serialization.md#polymorphic-deserialization) |
| Build an error response | [docs/openapi-and-serialization.md: Customizing Problem Details](docs/openapi-and-serialization.md#customizing-problem-details) |
| Work on authentication, tokens, cookies, or multi-server auth | [docs/openiddict-authentication.md](docs/openiddict-authentication.md) |
| Change what the generated Management API document contains | [Management API: Updating `OpenApi.json`](../Umbraco.Cms.Api.Management/CLAUDE.md#updating-openapijson) |

---

## Rules

- **Handlers stay virtual.** `SchemaIdHandler`, `OperationIdHandler` and the other handlers are left unsealed with virtual members so consuming APIs can override them. See [Virtual Handlers for Extensibility](docs/openapi-and-serialization.md#virtual-handlers-for-extensibility).
- **First matching handler wins.** A handler registered with `AddSingleton` never wins against a built-in one that also matches. See [Adding a Custom OpenAPI Handler](docs/openapi-and-serialization.md#adding-a-custom-openapi-handler).
- **HTTPS**: `DisableTransportSecurityRequirement` for local dev only (ConfigureOpenIddict.cs:14). **Warning**: Never disable in production.

### Usage Pattern

Consuming APIs call `builder.AddUmbracoApiOpenApiUI().AddUmbracoOpenIddict()`

---

## Project Structure (46 files)

```
Umbraco.Cms.Api.Common/
├── OpenApi/                    # Schema/Operation ID handlers for Swagger
│   ├── SchemaIdHandler.cs     # Generates schema IDs (e.g., "PagedUserModel")
│   ├── OperationIdHandler.cs  # Generates operation IDs
│   └── SubTypesHandler.cs     # Polymorphism support
├── Serialization/              # JSON type resolution
│   └── UmbracoJsonTypeInfoResolver.cs
├── Configuration/              # Options configuration
│   ├── ConfigureUmbracoSwaggerGenOptions.cs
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
- **Swashbuckle** - OpenAPI/Swagger documentation generation
- **OpenIddict** - OAuth 2.0/OpenID Connect authentication
- **Asp.Versioning** - API versioning
- **System.Text.Json** - Polymorphic JSON serialization

### Dependencies

- `Umbraco.Core` - Domain models and service contracts
- `Umbraco.Web.Common` - Web functionality

### Design Patterns

1. **Strategy Pattern** - `ISchemaIdHandler`, `IOperationIdHandler` (extensible via inheritance)
2. **Builder Pattern** - `ProblemDetailsBuilder` for fluent error responses
3. **Options Pattern** - All configuration via `IConfigureOptions<T>`

### Key Classes

| Class | Purpose | File |
|-------|---------|------|
| `ProblemDetailsBuilder` | Build RFC 7807 error responses | Builders/ProblemDetailsBuilder.cs |
| `SchemaIdHandler` | Generate OpenAPI schema IDs | OpenApi/SchemaIdHandler.cs |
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
# 1. Run Management API
# 2. Navigate to /umbraco/swagger/
# 3. Check schema IDs and operation IDs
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
| [docs/openapi-and-serialization.md](docs/openapi-and-serialization.md) | Virtual handlers, schema ID sanitization, generic type naming, polymorphic `$type` deserialization, custom handlers, problem details, Swashbuckle and Asp.Versioning |
| [docs/openiddict-authentication.md](docs/openiddict-authentication.md) | Reference tokens, token lifetime, PKCE, secure cookie-based token storage, multi-server requirements |

## Getting Help

- **Core patterns**: [Umbraco.Core](../Umbraco.Core/CLAUDE.md) - Core contracts and patterns
- **Official docs**: https://docs.umbraco.com/
- **OpenIddict docs**: https://documentation.openiddict.com/
