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

## Back-Office Authentication (v19+)

Back-office sessions are a single httpOnly cookie (no client-side tokens); the old `HideBackOfficeTokensHandler` token-hiding layer was removed. OpenIddict remains for API users only. See [Backoffice: security](../../Umbraco.Web.UI.Client/docs/security.md#authentication--authorization) for the full model.

The back-office authorization policies accept both the cookie scheme
(`Constants.Security.BackOfficeAuthenticationType`) and the OpenIddict validation scheme; see
`BackOfficeAuthPolicyBuilderExtensions`. Cookie behaviour (expiry, renewal, SameSite) is
configured in `ConfigureBackOfficeCookieOptions`. Whether an unauthenticated request gets a
401/403 or a 302 to the login page follows ASP.NET Core's endpoint metadata: `[ApiController]` on
`ManagementApiControllerBase` disables the redirect, and `[AllowCookieRedirect]` opts an endpoint
back in (the OAuth `authorize` action).

- ASP.NET Core Data Protection protects both the auth cookie and OpenIddict tokens
- Back-office requests must include credentials (`credentials: include` for fetch)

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
