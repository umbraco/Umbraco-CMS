# Project Structure

[← Umbraco.Core](../CLAUDE.md)

Where things live in Umbraco.Core, what it depends on, and how to find your way around it.

## What Lives Here vs. Other Projects

- **Umbraco.Core**: Interfaces, models, notifications, service contracts, core business logic, configuration models
- **Umbraco.Infrastructure**: Concrete implementations (repositories, database access, file systems, concrete services)
- **Umbraco.Web.Common**: Web-specific functionality (controllers, middleware, routing)
- **Umbraco.Cms.Api.Common**: API endpoints and DTOs

## Key Directory Structure

### Core Domain Areas

```
/Models                     - Domain models and DTOs
├── /Entities              - Base entity interfaces (IEntity, IUmbracoEntity, ITreeEntity)
├── /ContentEditing        - Content editing models and DTOs
├── /ContentPublishing     - Publishing-related models
├── /Membership            - User, member, and group models
├── /PublishedContent      - Published content abstractions
├── /DeliveryApi          - Delivery API models
└── /Blocks               - Block List/Grid models

/Services                   - Service interfaces (~237 files!)
├── /OperationStatus       - Enums for service operation results (48 status types)
├── /ContentTypeEditing    - Content type editing services
├── /Navigation            - Navigation services
└── /ImportExport          - Import/export services

/Notifications              - Event notification system (100+ notification types)
/Events                     - Event infrastructure and handlers
```

### Infrastructure & Patterns

```
/Composing                  - Composer pattern for DI registration
/DependencyInjection        - IUmbracoBuilder and DI extensions
/Scoping                    - Unit of work pattern (ICoreScopeProvider)
/Cache                      - Caching abstractions and refreshers
├── /Refreshers            - Cache invalidation for distributed systems
└── /NotificationHandlers  - Cache invalidation via notifications

/PropertyEditors            - Property editor abstractions
├── /ValueConverters       - Convert stored values to typed values
├── /Validation            - Property validation infrastructure
└── /DeliveryApi          - Delivery API property converters

/Persistence                - Repository interfaces (no implementations!)
├── /Repositories          - Repository contracts
└── /Querying              - Query abstractions
```

### Supporting Functionality

```
/Configuration              - Configuration models and settings
├── /Models                - Strongly-typed settings (50+ configuration classes)
└── /UmbracoSettings       - Legacy Umbraco settings

/Extensions                 - Extension methods (100+ extension files)
/Mapping                    - Object mapping abstractions (IUmbracoMapper)
/Serialization              - JSON serialization configuration
/Security                   - Security abstractions and authorization
/Routing                    - URL routing abstractions
/Templates                  - Template/view abstractions
/Webhooks                   - Webhook event system
/HealthChecks               - Health check abstractions
/Telemetry                  - Telemetry/analytics
/Install & /Installer       - Installation infrastructure
```

## Navigation Tips

- **Finding a service**: Look in `/Services` for interfaces
- **Finding models**: Check `/Models` and subdirectories by domain
- **Finding notifications**: Browse `/Notifications` for available events
- **Finding configuration**: Check `/Configuration/Models`
- **Finding constants**: Search `Constants-*.cs` files
- **Understanding operation results**: Check `/Services/OperationStatus`

## Dependencies

### What Umbraco.Core Depends On
- Microsoft.Extensions.* - DI, Configuration, Logging, Caching, Options
- Microsoft.Extensions.Identity.Core - Identity infrastructure
- NO database dependencies
- NO web dependencies

### What Depends on Umbraco.Core
- **Umbraco.Infrastructure** - Implements all Core interfaces
- **Umbraco.PublishedCache.HybridCache** - Published content caching
- **Umbraco.Cms.Persistence.EFCore.SqlServer** / **EFCore.Sqlite** - EF Core provider packages
- **Umbraco.Cms.Api.Common** - API infrastructure
- All higher-level Umbraco projects

## Testing Considerations

The project has `InternalsVisibleTo` attributes for:
- `Umbraco.Tests`
- `Umbraco.Tests.Common`
- `Umbraco.Tests.UnitTests`
- `Umbraco.Tests.Integration`
- `Umbraco.Tests.Benchmarks`

Internal types are accessible in test projects for more thorough testing.
