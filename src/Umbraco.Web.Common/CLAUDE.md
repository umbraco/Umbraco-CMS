# Umbraco.Web.Common

[← Repository root](../../CLAUDE.md)

Shared ASP.NET Core web functionality for Umbraco CMS. Provides controllers, middleware, application builder extensions, security/identity, localization, and the UmbracoContext request pipeline.

**Project Type**: Class Library (NuGet package)
**Target Framework**: net10.0
**Package ID**: Umbraco.Cms.Web.Common
**Namespace**: Umbraco.Cms.Web.Common
**Dependencies**: Umbraco.Examine.Lucene, Umbraco.PublishedCache.HybridCache, MiniProfiler, Serilog, Asp.Versioning

This project provides the web layer foundation for Umbraco CMS:

1. **DI Registration** - `AddUmbraco()` entry point for service registration
2. **Application Pipeline** - `UmbracoApplicationBuilder` for middleware ordering
3. **Controllers** - Base classes for frontend and backoffice controllers
4. **UmbracoContext** - Request-scoped context with published content access
5. **Security** - Member sign-in, identity management, authentication middleware
6. **Middleware** - Boot failure handling, preview authentication, request routing

---

## Docs

| Doc | Covers |
|---|---|
| [docs/startup-and-pipeline.md](docs/startup-and-pipeline.md) | Folder structure, request pipeline flow, startup flow, DI entry point, application builder and pipeline filter hooks, built-in middleware, session configuration |
| [docs/request-context-and-routing.md](docs/request-context-and-routing.md) | UmbracoContext, UmbracoHelper, controller base classes, member sign-in, route values, route hijacking, virtual pages, extension method namespaces |

## Read Before Acting

| Before you... | Read |
|---|---|
| Add or change middleware, or change pipeline order | [Middleware convention](#middleware-convention) below + [docs/startup-and-pipeline.md](docs/startup-and-pipeline.md#application-builder-applicationbuilderumbracoapplicationbuildercs) |
| Change DI registration in `AddUmbraco()` / `AddWebComponents()` | [docs/startup-and-pipeline.md](docs/startup-and-pipeline.md#di-entry-point-dependencyinjectionumbracobuilderextensionscs) |
| Add a controller base class or change routing | [docs/request-context-and-routing.md](docs/request-context-and-routing.md) |
| Change member sign-in or external login auto-linking | [docs/request-context-and-routing.md](docs/request-context-and-routing.md#member-sign-in-securitymembersigninmanagercs) |
| Add or obsolete public API | [Avoiding Breaking Changes](../../docs/breaking-changes.md) |

---

## Middleware Convention

Middleware lives in `Middleware/` as a class implementing `IMiddleware`, registered as a singleton next to its dependencies' registration (generic middleware in `AddWebComponents`; feature-specific middleware where the feature's services are added, e.g. backoffice middleware in `AddBackOfficeCore`), and wired into the pipeline via `app.UseMiddleware<TMiddleware>()`. Companion `IApplicationBuilder` extension methods are thin one-line `UseMiddleware<T>()` wrappers — inline `builder.Use(async …)` lambdas bypass DI and are harder to test; `CspNonceExtensions` and `Web.UI/WebApplicationExtensions` are tiny pre-existing exceptions, not a precedent for new work.

The built-in middleware is described in [docs/startup-and-pipeline.md](docs/startup-and-pipeline.md#middleware).

---

## Project-Specific Notes

### Warning Suppressions (csproj lines 10-22)

Multiple analyzer warnings suppressed:
- SA1117, SA1401, SA1134 - StyleCop formatting
- ASP0019 - Header dictionary usage
- CS0618/SYSLIB0051 - Obsolete references
- IDE0040/SA1400 - Access modifiers
- SA1649 - File name matching

### InternalsVisibleTo

```xml
<InternalsVisibleTo>Umbraco.Tests.UnitTests</InternalsVisibleTo>
```

### Known Technical Debt

1. **MVC Global State** (UmbracoBuilderExtensions.cs:210-211): `AddControllersWithViews` modifies global app, order matters
2. **OptionsMonitor Hack** (AspNetCore/OptionsMonitorAdapter.cs:6): Temporary workaround for TypeLoader during ConfigureServices
3. **DisposeResources TODO** (UmbracoContext.cs:168-171): Empty dispose method marked for removal
4. **Pipeline Default Implementations** (IUmbracoPipelineFilter.cs:36,45): Default methods to remove in Umbraco 13
5. **SignIn Manager Sharing** (MemberSignInManager.cs:319,325): Could share code with backoffice sign-in

---

## Quick Reference

### Key Interfaces

| Interface | Implementation | Purpose |
|-----------|----------------|---------|
| `IUmbracoContext` | UmbracoContext | Request state |
| `IUmbracoContextFactory` | UmbracoContextFactory | Context creation |
| `IUmbracoContextAccessor` | (in Core) | Context access |
| `IMemberSignInManager` | MemberSignInManager | Member auth |
| `IUmbracoApplicationBuilder` | UmbracoApplicationBuilder | Pipeline config |

### Related Projects

| Project | Relationship |
|---------|--------------|
| [Umbraco.Core](../Umbraco.Core/CLAUDE.md) | Interface contracts |
| [Umbraco.Infrastructure](../Umbraco.Infrastructure/CLAUDE.md) | Service implementations |
| [Umbraco.Examine.Lucene](../Umbraco.Examine.Lucene/CLAUDE.md) | Search dependency |
| [Umbraco.PublishedCache.HybridCache](../Umbraco.PublishedCache.HybridCache/CLAUDE.md) | Caching dependency |
| [Umbraco.Web.UI](../Umbraco.Web.UI/CLAUDE.md) | Main web application (references this) |
| [Umbraco.Cms.Api.Common](../Umbraco.Cms.Api.Common/CLAUDE.md) | API layer (references this) |
