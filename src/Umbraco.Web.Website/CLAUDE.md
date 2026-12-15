# Umbraco.Web.Website

[← Repository root](../../CLAUDE.md)

Front-end website functionality for Umbraco CMS. Provides Surface controllers, member authentication/registration, content routing, and Razor view engine support for rendering published content.

**Project Type**: Class Library (NuGet package)
**Target Framework**: net10.0
**Package ID**: Umbraco.Cms.Web.Website
**Namespace**: Umbraco.Cms.Web.Website
**Dependencies**: Umbraco.Web.Common

This project provides the front-end website layer:

1. **Surface Controllers** - POST/GET controllers for forms and user interactions
2. **Member Authentication** - Login, registration, profile, 2FA, external logins
3. **Content Routing** - Dynamic route value transformation for Umbraco content
4. **View Engines** - Custom Razor view locations and profiling wrappers
5. **Public Access** - Protected content with member authentication

---

## Docs

| Doc | Covers |
|---|---|
| [docs/components.md](docs/components.md) | Folder structure, `SurfaceController`, `UmbracoRouteValueTransformer` (including Surface controller POST handling and the `ufprt` reserved keys), `AddWebsite()`, member controllers, `UmbLoginController`, `RedirectToUmbracoPageResult` |

## Read Before Acting

| Before you... | Read |
|---|---|
| Change front-end content routing or Surface controller POST handling | [Request Flow](#request-flow) below + [docs/components.md](docs/components.md#umbracoroutevaluetransformer-routingumbracoroutevaluetransformercs) |
| Add or change a member Surface controller | [docs/components.md](docs/components.md#member-controllers) |
| Change the request pipeline, base controllers or UmbracoContext | [Umbraco.Web.Common](../Umbraco.Web.Common/CLAUDE.md) |
| Add or obsolete public API | [Avoiding Breaking Changes](../../docs/breaking-changes.md) |

---

## Request Flow

```
HTTP Request → UmbracoRouteValueTransformer.TransformAsync()
                    ↓
              Check UmbracoContext exists
                    ↓
              Check routable document filter
                    ↓
              RouteRequestAsync() → IPublishedRouter
                    ↓
              UmbracoRouteValuesFactory.CreateAsync()
                    ↓
              PublicAccessRequestHandler (protected content)
                    ↓
              Check for Surface controller POST (ufprt)
                    ↓ (if POST)
              HandlePostedValues() → Surface Controller
                    ↓ (else)
              Return route values → Render Controller
```

---

## View Engine Configuration

**Custom View Locations**:
- `RenderRazorViewEngineOptionsSetup` - /Views/{controller}/{action}.cshtml
- `PluginRazorViewEngineOptionsSetup` - /App_Plugins/{area}/Views/...
- `ProfilingViewEngine` - MiniProfiler wrapper for view timing

---

## Project-Specific Notes

**Warning Suppressions** (csproj lines 10-18): ASP0019, CS0618, SA1401, SA1649, IDE1006

**InternalsVisibleTo**: Umbraco.Tests.UnitTests, Umbraco.Tests.Integration

**Known Technical Debt**:
1. Load balanced setup needs review (UmbracoBuilderExtensions.cs:47)
2. UmbracoContext re-assignment pattern (UmbracoRouteValueTransformer.cs:229-232)
3. Obsolete constructor without IDocumentUrlService (removal in Umbraco 18)

**Surface Controller Form Token (ufprt)**: Encrypted route token prevents tampering. Hidden field includes controller/action/area encrypted via Data Protection, decrypted in `UmbracoRouteValueTransformer.GetFormInfo()`.

**Public Access**: `PublicAccessRequestHandler` checks member authentication, redirects to login if needed.

---

## Quick Reference

**Startup**:
```csharp
builder.CreateUmbracoBuilder().AddWebsite().AddMembersIdentity().Build();
app.UseUmbraco().WithMiddleware(u => u.UseWebsite()).WithEndpoints(u => u.UseWebsiteEndpoints());
```

### Key Interfaces

| Interface | Implementation | Purpose |
|-----------|----------------|---------|
| `IControllerActionSearcher` | ControllerActionSearcher | Find controller actions |
| `IUmbracoRouteValuesFactory` | UmbracoRouteValuesFactory | Create route values |
| `IPublicAccessRequestHandler` | PublicAccessRequestHandler | Protected content |
| `IRoutableDocumentFilter` | RoutableDocumentFilter | Filter routable requests |

### Related Projects

| Project | Relationship |
|---------|--------------|
| [Umbraco.Web.Common](../Umbraco.Web.Common/CLAUDE.md) | Base controllers, UmbracoContext |
| [Umbraco.Core](../Umbraco.Core/CLAUDE.md) | Interfaces, routing contracts |
| [Umbraco.Infrastructure](../Umbraco.Infrastructure/CLAUDE.md) | Service implementations |
| [Umbraco.Web.UI](../Umbraco.Web.UI/CLAUDE.md) | Main web application (references this) |
