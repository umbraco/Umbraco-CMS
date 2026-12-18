# Umbraco.Core

[← Repository root](../../CLAUDE.md)

**Umbraco.Core** is the foundational layer of Umbraco CMS, containing the core domain models, services interfaces, events/notifications system, and essential abstractions. This project has NO database implementation and minimal external dependencies - it focuses on defining contracts and business logic.

**Package ID**: `Umbraco.Cms.Core`
**Namespace**: `Umbraco.Cms.Core`

Umbraco.Core defines the contracts. Domain **service** implementations mostly live here too (`Services/`); repository and other Infrastructure-backed implementations live in [Umbraco.Infrastructure](../Umbraco.Infrastructure/CLAUDE.md). See [Architecture: Core Architectural Decisions](../../docs/architecture.md#core-architectural-decisions).

---

## Common Gotchas

1. **Don't implement repositories in Core** - They belong in Infrastructure
2. **Always use scopes** - Database operations require a scope
3. **Complete scopes** - Forgot `scope.Complete()`? Changes won't save
4. **Notification timing** - *Saving notifications are cancellable, *Saved are not
5. **Service locator** - Don't use `IServiceProvider` directly, use DI
6. **Culture handling** - Many operations require explicit culture parameter
7. **Published vs Draft** - `IContent` is draft, `IPublishedContent` is published
8. **Constants** - Use constants instead of magic strings (property editor aliases, etc.)
9. **Distributed-cache-only publishers skip plain handlers** - handlers doing durable work (e.g. DB writes) must implement `IDistributedCacheNotificationHandler` / `IDistributedCacheAsyncNotificationHandler<T>`, or they won't fire under Umbraco Deploy and similar restricted scopes. Details: [Durable handlers vs. distributed-cache-only publishers](docs/patterns.md#durable-handlers-vs-distributed-cache-only-publishers).
10. **Outbound HTTP** - new code injects `IHttpClientFactory` and uses a named client from `AddHttpClients()`; `SharedHttpClient` is only a shim for call sites that can't take that dependency without a breaking change. Never publish an `HttpClient` before configuring it, or mutate a shared one's `DefaultRequestHeaders` after first use - `HttpHeaders` isn't thread safe.
11. **Nested settings are not bound on their own** - never inject a nested settings type as `IOptions<TNested>`; inject the parent settings and read the nested property. Details: [Only top-level settings are bound as options](docs/key-abstractions.md#only-top-level-settings-are-bound-as-options).

---

## Read Before Acting

| Before you... | Read |
|---|---|
| Add a service, or decide whether it belongs in Core or Infrastructure | [Architecture: Core Architectural Decisions](../../docs/architecture.md#core-architectural-decisions), then [Creating a New Service](docs/common-tasks.md#creating-a-new-service) |
| Change a public interface, constructor or method | [docs/breaking-changes.md](../../docs/breaking-changes.md) |
| Write a notification handler | [Notification System](docs/patterns.md#notification-system-event-handling) |
| Register services or collections | [Composer Pattern](docs/patterns.md#composer-pattern-di-registration) |
| Do database work from a service | [Scoping Pattern](docs/patterns.md#scoping-pattern-unit-of-work) |
| Add or inject a settings class | [Configuration](docs/key-abstractions.md#configuration) |
| Add a property editor | [Property Editors](docs/patterns.md#property-editors) and [Creating a Property Editor](docs/common-tasks.md#creating-a-property-editor) |
| Add a cache refresher | [Cache Refreshers](docs/patterns.md#cache-refreshers-distributed-cache) |
| Build a `WHERE IN` from a collection whose size depends on data | [Infrastructure: the 2100-parameter limit](../Umbraco.Infrastructure/CLAUDE.md#avoiding-the-sql-server-2100-parameter-limit) |

---

## Docs

| Doc | Covers |
|---|---|
| [docs/project-structure.md](docs/project-structure.md) | What lives here vs. other projects, directory structure, navigation tips, dependencies, `InternalsVisibleTo` |
| [docs/patterns.md](docs/patterns.md) | Service layer, notifications and durable handlers, composers, entity hierarchy, scoping, property editors, cache refreshers, architecture principles |
| [docs/key-abstractions.md](docs/key-abstractions.md) | Must-know interfaces and base classes, constants, UDIs, `Attempt`, configuration models and options binding |
| [docs/common-tasks.md](docs/common-tasks.md) | Worked examples: services, notification handlers, property editors, content, content types, configuration |

---

## Related

- Implementation details are in [Umbraco.Infrastructure](../Umbraco.Infrastructure/CLAUDE.md)
- Web functionality is in [Umbraco.Web.Common](../Umbraco.Web.Common/CLAUDE.md)
- API endpoints are in the Umbraco.Cms.Api.* projects, starting with [Umbraco.Cms.Api.Common](../Umbraco.Cms.Api.Common/CLAUDE.md)
- Official docs: https://docs.umbraco.com/
