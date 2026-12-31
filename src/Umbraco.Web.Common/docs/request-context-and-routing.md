# Request Context and Routing

[← Umbraco.Web.Common](../CLAUDE.md)

The request-scoped context, the Razor template helper, controller base classes, member sign-in and the routing primitives the website layer builds on.

## UmbracoContext (UmbracoContext/UmbracoContext.cs)

Request-scoped container for Umbraco request state.

**Key Properties**:
- `Content` → `IPublishedContentCache` (line 102)
- `Media` → `IPublishedMediaCache` (line 105)
- `Domains` → `IDomainCache` (line 108)
- `PublishedRequest` → Routed content for request (line 111)
- `InPreviewMode` → Preview cookie detected (lines 140-152)
- `OriginalRequestUrl` / `CleanedUmbracoUrl` - Request URLs

**Preview Detection** (lines 154-166):
```csharp
private void DetectPreviewMode()
{
    // Check preview cookie, verify not backoffice request
    var previewToken = _cookieManager.GetCookieValue(Constants.Web.PreviewCookieName);
    _previewing = _previewToken.IsNullOrWhiteSpace() == false;
}
```

## UmbracoHelper (UmbracoHelper.cs)

Template helper for Razor views (scoped lifetime).

**Content Retrieval** (lines 192-317):
- `Content(id)` - Get by int, Guid, string, or Udi
- `Content(ids)` - Batch retrieval
- `ContentAtRoot()` - Root content items

**Media Retrieval** (lines 320-424):
- Same pattern as content

**Dictionary** (lines 102-189):
- `GetDictionaryValue(key)` - Localized string lookup
- `GetDictionaryValueOrDefault(key, defaultValue)`
- `CultureDictionary` - Current culture dictionary

## Controller Base Classes

| Controller | Purpose | Features |
|------------|---------|----------|
| `UmbracoController` | Base MVC controller | Simple base, debug InstanceId |
| `UmbracoAuthorizedController` | Backoffice controllers | `[Authorize(BackOfficeAccess)]`, `[DisableBrowserCache]` |
| `PluginController` | Plugin/package controllers | UmbracoContext, Services, AppCaches, ProfilingLogger |
| `UmbracoApiController` | Legacy API controller | **Obsolete** - Use ASP.NET Core ApiController |
| `IRenderController` | Frontend rendering marker | Route hijacking support |

**PluginController** (lines 18-104):
- Provides `UmbracoContext`, `DatabaseFactory`, `Services`, `AppCaches`
- Static metadata caching with `ConcurrentDictionary<Type, PluginControllerMetadata>`
- Auto-discovers `[PluginController]` and `[IsBackOffice]` attributes

## Member Sign-In (Security/MemberSignInManager.cs)

ASP.NET Core Identity sign-in manager for members.

**Key Features**:
- External login with auto-linking (lines 112-142)
- Two-factor authentication support (lines 162-172)
- Auto-link and create member accounts (lines 180-267)

**Auto-Link Flow** (lines 180-267):
1. Check if auto-link enabled and email available
2. Find or create member by email
3. Call `OnAutoLinking` callback for customization
4. Add external login link
5. Sign in or request 2FA

**Result Types** — nested in `MemberSignInManager`, consumed by
`UmbExternalLoginController.ExternalLoginCallback` (Umbraco.Web.Website), which maps each to a
member-facing error message:
- `ExternalLoginSignInResult.NotAllowed` - Login refused by callback
- `AutoLinkSignInResult.FailedNotLinked` - Provider not linked to an account
- `AutoLinkSignInResult.FailedNoEmail` - No email from provider
- `AutoLinkSignInResult.FailedNoName` - No name from provider when creating a new account
- `AutoLinkSignInResult.FailedCreatingUser` - User creation failed
- `AutoLinkSignInResult.FailedLinkingUser` - Link creation failed
- `AutoLinkSignInResult.FailedException` - An auto-link callback threw

The back office has its own separate `AutoLinkSignInResult` / `ExternalLoginSignInResult` in
`Umbraco.Cms.Api.Management.Security`, with an overlapping but not identical set of values — check
which one you have before adding or handling a value.

---

## UmbracoRouteValues (Routing/UmbracoRouteValues.cs)

Container for routed request data:
- `PublishedRequest` - The resolved content request
- `ControllerActionDescriptor` - MVC routing info
- `TemplateName` - Resolved template name
- `DefaultActionName` = "Index"

## Route Hijacking

Implement `IRenderController` to handle specific content types:
```csharp
public class ProductController : Controller, IRenderController
{
    public IActionResult Index() => View();
}
```

## Virtual Pages

Implement `IVirtualPageController` for URL-to-content mapping without physical content nodes.

## Extension Method Namespaces

Most extensions are in `Umbraco.Extensions` namespace:
- `HttpRequestExtensions` - Request helpers
- `LinkGeneratorExtensions` - URL generation
- `BlockGridTemplateExtensions` - Block grid rendering
- `ImageCropperTemplateExtensions` - Image cropping
