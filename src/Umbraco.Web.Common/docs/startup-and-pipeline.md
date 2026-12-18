# Startup and Pipeline

[← Umbraco.Web.Common](../CLAUDE.md)

How Umbraco boots in an ASP.NET Core host: the DI entry points, the middleware order, the pipeline filter hooks and the built-in middleware.

## Folder Structure

```
Umbraco.Web.Common/
├── ApplicationBuilder/
│   ├── IUmbracoApplicationBuilder.cs          # Builder interface
│   ├── IUmbracoPipelineFilter.cs              # Pipeline customization hooks
│   └── UmbracoApplicationBuilder.cs           # Middleware orchestration (170 lines)
├── AspNetCore/
│   ├── AspNetCoreIpResolver.cs                # IP address resolution
│   ├── AspNetCorePasswordHasher.cs            # Identity password hashing
│   ├── AspNetCoreRequestAccessor.cs           # Request access abstraction
│   └── OptionsMonitorAdapter.cs               # Config monitoring wrapper
├── Controllers/
│   ├── IRenderController.cs                   # Frontend controller marker
│   ├── IVirtualPageController.cs              # Virtual page support
│   ├── PluginController.cs                    # Plugin controller base
│   ├── UmbracoAuthorizedController.cs         # Backoffice authorized base
│   └── UmbracoController.cs                   # Base MVC controller
├── DependencyInjection/
│   └── UmbracoBuilderExtensions.cs            # AddUmbraco(), AddUmbracoCore() (338 lines)
├── Extensions/
│   ├── BlockGridTemplateExtensions.cs         # Block grid Razor helpers
│   ├── BlockListTemplateExtensions.cs         # Block list Razor helpers
│   ├── HttpRequestExtensions.cs               # Request utility methods
│   ├── ImageCropperTemplateExtensions.cs      # Image crop Razor helpers
│   ├── LinkGeneratorExtensions.cs             # URL generation helpers
│   ├── WebApplicationExtensions.cs            # BootUmbracoAsync() (32 lines)
│   └── [30+ extension classes]
├── Filters/
│   ├── BackOfficeCultureFilter.cs             # Culture detection
│   ├── DisableBrowserCacheAttribute.cs        # Cache control headers
│   ├── UmbracoMemberAuthorizeAttribute.cs     # Member authorization
│   └── ValidateUmbracoFormRouteStringAttribute.cs
├── Localization/
│   ├── UmbracoBackOfficeIdentityCultureProvider.cs
│   └── UmbracoPublishedContentCultureProvider.cs
├── Middleware/
│   ├── BootFailedMiddleware.cs                # Startup failure handling (81 lines)
│   ├── PreviewAuthenticationMiddleware.cs     # Preview mode auth (84 lines)
│   └── UmbracoBackOfficeCacheHeadersMiddleware.cs  # Cache-Control on cache-busted backoffice asset path
├── Routing/
│   ├── IAreaRoutes.cs                         # Area routing interface
│   ├── IRoutableDocumentFilter.cs             # Content routing filter
│   ├── UmbracoRouteValues.cs                  # Route data container (60 lines)
│   └── UmbracoVirtualPageRoute.cs             # Virtual page routing
├── Security/
│   ├── MemberSignInManager.cs                 # Member sign-in (350 lines)
│   ├── UmbracoSignInManager.cs                # Base sign-in manager
│   ├── IMemberSignInManager.cs                # Sign-in interface
│   └── EncryptionHelper.cs                    # Surface controller encryption
├── Templates/
│   └── TemplateRenderer.cs                    # Razor template rendering
├── UmbracoContext/
│   ├── UmbracoContext.cs                      # Request context (173 lines)
│   └── UmbracoContextFactory.cs               # Context creation (75 lines)
├── UmbracoHelper.cs                           # Template helper (427 lines)
└── Umbraco.Web.Common.csproj                  # Project configuration (48 lines)
```

## Request Pipeline Flow

```
WebApplication.BootUmbracoAsync()
        ↓
UseUmbraco().WithMiddleware()
        ↓
┌──────────────────────────────┐
│ UmbracoApplicationBuilder    │
│  ├─ RunPrePipeline()         │
│  ├─ BootFailedMiddleware     │
│  ├─ UseUmbracoCore()         │
│  ├─ UseStaticFiles()         │
│  ├─ UseRouting()             │
│  ├─ UseAuthentication()      │
│  ├─ UseAuthorization()       │
│  ├─ UseRequestLocalization() │
│  └─ RunPostPipeline()        │
└──────────────────────────────┘
        ↓
WithEndpoints() → Content routing
```

## Startup Flow

```csharp
// Program.cs
builder.Services.AddUmbraco(webHostEnvironment, config)
    .AddUmbracoCore()
    .AddMvcAndRazor()
    .AddWebComponents()
    .AddUmbracoProfiler()
    .Build();

await app.BootUmbracoAsync();
app.UseUmbraco()
    .WithMiddleware(u => u.UseBackOffice())
    .WithEndpoints(u => u.UseBackOfficeEndpoints());
```

---

## DI Entry Point (DependencyInjection/UmbracoBuilderExtensions.cs)

**AddUmbraco()** (lines 77-123) - Creates `IUmbracoBuilder` and registers core services:
```csharp
public static IUmbracoBuilder AddUmbraco(
    this IServiceCollection services,
    IWebHostEnvironment webHostEnvironment,
    IConfiguration config)
```

Key registrations:
- Sets `DataDirectory` for database paths (line 97-99)
- Creates `HttpContextAccessor` singleton (line 104-105)
- Initializes `AppCaches` with request-scoped cache
- Creates `TypeLoader` for assembly scanning
- Returns `UmbracoBuilder` for fluent configuration

**AddUmbracoCore()** (lines 131-173) - Registers ASP.NET Core-specific services:
- `IHostingEnvironment` → `AspNetCoreHostingEnvironment`
- `IBackOfficeInfo` → `AspNetCoreBackOfficeInfo`
- `IDbProviderFactoryCreator` with SQL syntax providers
- Telemetry providers and application lifetime

**AddWebComponents()** (lines 222-288) - Registers web-specific services:
- Session with `UMB_SESSION` cookie (line 229)
- API versioning configuration
- Password hasher, cookie manager, IP resolver
- `UmbracoHelper`, `UmbracoContextFactory`
- All middleware as singletons

## Application Builder (ApplicationBuilder/UmbracoApplicationBuilder.cs)

Orchestrates middleware registration in correct order.

**WithMiddleware()** (lines 49-65):
1. `RunPrePipeline()` - Custom filters before Umbraco middleware
2. `RegisterDefaultRequiredMiddleware()` - Core middleware stack
3. `RunPostPipeline()` - Custom filters after
4. User-provided middleware callback

**RegisterDefaultRequiredMiddleware()** (lines 70-104):
```csharp
UseUmbracoCoreMiddleware();
AppBuilder.UseUmbracoMediaFileProvider();
AppBuilder.UseUmbracoBackOfficeRewrites();
AppBuilder.UseStaticFiles();
AppBuilder.UseUmbracoPluginsStaticFiles();
AppBuilder.UseRouting();
AppBuilder.UseAuthentication();
AppBuilder.UseAuthorization();
AppBuilder.UseAntiforgery();
AppBuilder.UseRequestLocalization();
AppBuilder.UseSession();
```

**Pipeline Filter Hooks** (IUmbracoPipelineFilter):
- `OnPrePipeline()` - Before any Umbraco middleware
- `OnPreRouting()` - Before UseRouting()
- `OnPostRouting()` - After UseRouting()
- `OnPostPipeline()` - After all Umbraco middleware
- `OnEndpoints()` - Before endpoint mapping

## Middleware

New middleware follows the [Middleware Convention](../CLAUDE.md#middleware-convention).

**BootFailedMiddleware** (lines 17-81):
- Intercepts requests when `RuntimeLevel == BootFailed`
- Debug mode: Rethrows exception for stack trace
- Production: Shows `BootFailed.html` error page

**PreviewAuthenticationMiddleware** (lines 14-75):
- Adds backoffice identity to principal for preview requests
- Skips client-side requests and backoffice paths
- Re-authenticates the request against the backoffice cookie scheme (`context.AuthenticateAsync(Constants.Security.BackOfficeAuthenticationType)`) — preview no longer carries its own token/identity, it rides the backoffice's long-lived auth cookie
- On success, flags the request as an active preview session via `IPreviewSessionService.Start()` (in `Umbraco.Core`) — `PublishedContentStatusFilteringService` and the HybridCache document/element services read this back via `IsActive()` to decide draft vs. published content

**UmbracoBackOfficeCacheHeadersMiddleware**:
- Sets `Cache-Control` on responses under the cache-busted backoffice asset prefix (`/umbraco/backoffice/<hash>/…`): `public, max-age=31536000, immutable` only for file names carrying a content hash (`name-AbC123xY.js`); `no-cache` for stable names (`index.js`, lang files, fonts), which a deployment overwrites in place, and for everything in debug mode
- Runs before `UseUmbracoBackOfficeRewrites` so the original (hash-bearing) path can be matched
- Non-destructive: uses `Response.OnStarting` + `ContainsKey` guard so any consumer override wins

## Session Configuration

Default session cookie (lines 227-231):
```csharp
options.Cookie.Name = "UMB_SESSION";
options.Cookie.HttpOnly = true;
```

Can be overridden by calling `AddSession` after `AddWebComponents`.

