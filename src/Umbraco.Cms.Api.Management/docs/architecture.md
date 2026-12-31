# Architecture

[← Umbraco.Cms.Api.Management](../CLAUDE.md)

## Target Framework
- **.NET 11.0** (`net11.0`)
- **C# 12** with nullable reference types enabled
- **ASP.NET Core** Web API

## Key Technologies
- **Web Framework**: ASP.NET Core MVC with `Asp.Versioning.Mvc` (v1.0 and v1.1)
- **OpenAPI**: Microsoft.AspNetCore.OpenApi with custom transformers, Swagger UI via Swashbuckle
- **Authentication**: OpenIddict via `Umbraco.Cms.Api.Common` (reference tokens, not JWT)
- **Authorization**: Policy-based with `IAuthorizationService`
- **Validation**: FluentValidation via base controllers
- **Serialization**: System.Text.Json with custom converters
- **Mapping**: Manual presentation factories (no AutoMapper)
- **Patching**: Custom patch engine for PATCH operations (Umbraco.Cms.Api.Management.Patching)
  - ⚠️ Legacy JsonPatch.Net support (IJsonPatchService) still available but **obsolete** - scheduled for removal in v19
- **Real-time**: SignalR hubs (`BackofficeHub`, `ServerEventHub`)
- **DI**: Microsoft.Extensions.DependencyInjection via `ManagementApiComposer`

## Project Structure
```
src/Umbraco.Cms.Api.Management/
├── Controllers/                   # 54+ domain-specific controller folders
│   ├── Document/                  # Document (content) CRUD + publish/unpublish
│   ├── Media/                     # Media CRUD + upload
│   ├── Member/                    # Member management
│   ├── User/                      # User management
│   ├── DataType/                  # Data type configuration
│   ├── DocumentType/              # Content type schemas
│   ├── Template/                  # Razor template management
│   ├── Dictionary/                # Localization dictionary
│   ├── Language/                  # Language/culture config
│   ├── Security/                  # Auth, login, external logins
│   ├── Install/                   # Installation wizard
│   ├── Upgrade/                   # Upgrade operations
│   ├── LogViewer/                 # Log browsing
│   ├── HealthCheck/               # Health check dashboard
│   ├── Webhook/                   # Webhook management
│   └── [48 more domains...]
│
├── ViewModels/                    # Request/response DTOs (one folder per domain)
├── Factories/                     # Domain model → ViewModel converters
├── Services/                      # Business logic (thin layer over Core.Services)
├── Mapping/                       # ViewModel → domain model mappers
├── Security/                      # Auth providers, sign-in manager, external logins
├── OpenApi/                       # OpenAPI transformers (schema, operation, security)
├── Routing/                       # Route configuration, SignalR hubs
├── DependencyInjection/           # Service registration (55+ files)
├── Middleware/                    # Preview, server events
├── Configuration/                 # IOptions configurators
├── Filters/                       # Action filters
├── Serialization/                 # JSON converters
└── OpenApi.json                   # Embedded OpenAPI spec (1.3MB)
```

## Dependencies
- **Umbraco.Cms.Api.Common** - Shared API infrastructure (base controllers, OpenAPI config)
- **Umbraco.Infrastructure** - Service implementations, data access
- **Umbraco.PublishedCache.HybridCache** - Published content queries
- **Microsoft.AspNetCore.OpenApi** - OpenAPI document generation
- **Swashbuckle.AspNetCore.SwaggerUI** - Swagger UI

### External Integrations
None directly in this project. All integrations handled by:
- **Umbraco.Infrastructure** - External search, media, email providers
- **Umbraco.Core** - External data sources, webhooks

## Design Patterns
1. **Controller-per-Operation** - Each endpoint is a separate controller class
   - Example: `CreateDocumentController`, `UpdateDocumentController`, `DeleteDocumentController`
   - Enables fine-grained authorization and operation-specific logic
   - **Responsibilities**: entrypoint/routing, authorization and mapping
   - **avoid**: business logic directly in controllers (there are a few known violations)

2. **Presentation Factory Pattern** - Factories convert domain models to ViewModels
   - Example: `IDocumentEditingPresentationFactory` (src/Umbraco.Cms.Api.Management/Factories/)
   - Separation: Controllers → Factories → ViewModels

3. **Attempt Pattern** - Operations return `Attempt<TResult, TStatus>` for status-based error handling
   - Controllers map status enums to HTTP status codes via helper methods

4. **Authorization Service Pattern** - All authorization via `IAuthorizationService`, not attributes
   - Checked in base controller methods (see `ManagementApiControllerBase`)

5. **Options Pattern** - All configuration via `IOptions<T>` (security, routing, OpenAPI)

6. **SignalR Event Broadcasting** - Real-time notifications via `BackofficeHub` and `ServerEventHub`

## Key Design Decisions

**Why Controller-per-Operation?** (not RESTful resource-based controllers)
- Fine-grained authorization per operation
- Operation-specific request/response models
- Clearer OpenAPI documentation
- Example: 20+ controllers in `Controllers/Document/` for different operations

**Why 1,317 files for one API?**
- Controller-per-operation pattern = many controllers
- 54 domains × average 10-20 operations per domain
- Tradeoff: Verbose but explicit, easier to navigate than megacontrollers

**Why Manual Factories instead of AutoMapper?**
- Explicit control over mapping logic
- Easier debugging (no magic)
- Better performance (no reflection overhead)
- See `Factories/` directory (92 factory classes)

**Why manual factories instead of AutoMapper?**
- Performance: No reflection overhead
- Debuggability: Step through mapping logic
- Control: Complex mappings (e.g., security trimming) require custom logic

### Embedded OpenAPI Spec

**Embedded OpenAPI Spec** (OpenApi.json - 1.3MB):
- Pre-generated, embedded as resource
- Served for client SDK generation
- **Why?** Deterministic output, faster startup (no runtime generation)

**Why embedded OpenApi.json?**
- Deterministic OpenAPI spec for client generation
- Faster startup (no runtime generation)
- Easier versioning (commit changes to spec)
- Added `OpenAPIContractTest` to test that all operations are exported

How to regenerate it: [OpenAPI](../CLAUDE.md#openapi).

### SignalR for Real-time

- `BackofficeHub` (`/umbraco/backofficeHub`) - Generic payload broadcast
- `ServerEventHub` (`/umbraco/serverEventHub`) - Entity change events, filtered per user
- `PreviewHub` (`/umbraco/PreviewHub`) - Content refresh notifications for the preview window
- Every hub class carries `[Authorize(Policy = AuthorizationPolicies.BackOfficeAccess)]`. `MapHub` copies it onto the negotiate and connection endpoints, so an unattributed hub is reachable anonymously. `PreviewRoutesTests` and `BackOfficeAreaRoutesTests` assert this for every mapped hub endpoint.

## Known Limitations

1. **API Versioning**: Currently v1.0 and v1.1
   - Future versions will require new controller classes or action methods

2. **Batch Operations**: Limited batch endpoint support
   - Most operations are single-entity (create one document at a time)

3. **Real-time Limits**: SignalR hubs don't scale beyond single-server without Redis backplane
   - Configure Redis for multi-server setups

4. **File Upload Size**: Controlled by parent app (Umbraco.Web.UI)
   - This project doesn't set limits

## Performance Considerations

**Caching**:
- Published content cached via `Umbraco.PublishedCache.HybridCache`
- Controllers query cache, not database (for published content)

**Background Jobs**:
- Long-running operations (publish with descendants, export) return job ID
- Poll result endpoint for completion
- See `Controllers/Document/PublishDocumentWithDescendantsResultController.cs`

**OpenAPI Generation**:
- Pre-generated (OpenApi.json embedded)
- Runtime generation disabled for performance
