# OpenIddict Authentication

[← Umbraco.Cms.Api.Common](../CLAUDE.md)

Frontend-side auth pitfalls are in [Backoffice: security](../../Umbraco.Web.UI.Client/docs/security.md#authentication--authorization) and [Backoffice: auth and cross-tab coordination](../../Umbraco.Web.UI.Client/docs/edge-cases.md#auth--cross-tab-coordination).

## Key Configuration (DependencyInjection/UmbracoBuilderAuthExtensions.cs)

**Reference Tokens over JWT** (line 76-80):
```csharp
// Enable reference tokens
// - see https://documentation.openiddict.com/configuration/token-storage.html
options
    .UseReferenceAccessTokens()
    .UseReferenceRefreshTokens();
```

**Why**: More secure (revocable), better for load balancing, uses ASP.NET Core Data Protection.

**Token Lifetime** (line 88-91):
```csharp
// Make the access token lifetime 25% of the refresh token lifetime
options.SetAccessTokenLifetime(new TimeSpan(timeOut.Ticks / 4));
options.SetRefreshTokenLifetime(timeOut);
```

**PKCE Required** (line 59-63):
```csharp
// Enable authorization code flow with PKCE
options
    .AllowAuthorizationCodeFlow()
    .RequireProofKeyForCodeExchange()
    .AllowRefreshTokenFlow();
```

**Endpoints**: Backoffice `/umbraco/management/api/v1/security/*`, Member `/umbraco/member/api/v1/security/*`

## Secure Cookie-Based Token Storage (v17+)

**Implementation** (DependencyInjection/HideBackOfficeTokensHandler.cs):

Back-office tokens are hidden from client-side JavaScript via HTTP-only cookies:

```csharp
private const string AccessTokenCookieKey = "__Host-umbAccessToken";
private const string RefreshTokenCookieKey = "__Host-umbRefreshToken";

// Tokens are encrypted via Data Protection and stored in cookies
SetCookie(httpContext, AccessTokenCookieKey, context.Response.AccessToken);
context.Response.AccessToken = "[redacted]";  // Client sees redacted value
```

**Key Security Features** (lines 143-165): `HttpOnly`, `IsEssential`, `Path="/"`, `Secure` (HTTPS), `__Host-` prefix

**Configuration**: `BackOfficeTokenCookieSettings.Enabled` (default: true in v17+)

**Implications**: Client-side cannot access tokens; encrypted with Data Protection; load balancing needs shared key ring; API requests need `credentials: include`

## OpenIddict Multi-Server

- Requires shared Data Protection key ring
- All servers must have synchronized clocks (NTP)
- Reference tokens require database storage
- Signing/encryption credentials come from `ISecurityTokenCredentialsProvider` (default: ephemeral per server).
  Identity tokens are JWTs signed with them even with Data Protection enabled, so load balanced sites whose
  external clients validate identity tokens must register a provider returning shared credentials (e.g. certificates)

## Configuration

The HTTPS rule (`DisableTransportSecurityRequirement`, local dev only) is in [Rules](../CLAUDE.md#rules).

## External Dependencies

**OpenIddict**:
- OAuth 2.0 / OpenID Connect provider
- Version: See `Directory.Packages.props`
- Uses ASP.NET Core Data Protection for token encryption
