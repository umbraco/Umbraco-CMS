# Security

[← Umbraco.Cms.Api.Management](../CLAUDE.md)

## Authentication & Authorization
**Method**: OpenIddict (OAuth 2.0) via Umbraco.Cms.Api.Common
- Reference tokens (not JWT) stored in database
- Token validation via OpenIddict middleware
- ASP.NET Core Data Protection for token encryption

Token configuration and cookie storage: [Api.Common: OpenIddict authentication](../../Umbraco.Cms.Api.Common/docs/openiddict-authentication.md).

**Authorization**:
- Basic authorization is done trough policies and the `AuthorizeAttribute`
```csharp
// Example from DocumentTreeControllerBase.cs, the user needs at least access to a section that uses trees
[Authorize(Policy = AuthorizationPolicies.SectionAccessForContentTree)]
```
- Authorization that needs (parts of) the payload are done manually trough the IAuthorizationService
```csharp
// Example from CreateDocumentController.cs:22
private readonly IAuthorizationService _authorizationService;

// Authorization checked in base controller methods, not attributes
protected async Task<IActionResult> HandleRequest(request, Func<Task<IActionResult>> handler)
{
    var authResult = await _authorizationService.AuthorizeAsync(User, request, policy);
    // ...
}
```

**Policies** (defined in Security/Authorization/):
- `ContentPermissionHandler` - Document/Media CRUD permissions
- `SectionAccessHandler` - Backoffice section access
- `UserGroupPermissionHandler` - Admin operations

**Password Requirements** (Security/ConfigureBackOfficeIdentityOptions.cs:18):
- See Identity options configuration

## External Login Providers
**Location**: `Security/BackOfficeExternalLoginProviders.cs`
- Google, Microsoft, OpenID Connect providers
- Auto-linking with `ExternalSignInAutoLinkOptions`
- **Critical**: Validate external claims before auto-linking users
- **Only `UserKind.Default` users can sign in.** Auto-linking matches on the external login's email
  address, and emails are unique across all users regardless of kind — so the match can be an API
  user, which is non-interactive by design. Refused both at the link
  (`AutoLinkSignInResult.FailedUnsupportedUserKind`) and at sign in (`CanSignInAsync`).
- **Nothing consumes the result types** in `Security/AutoLinkSignInResult.cs`:
  `BackOfficeController.AuthorizeExternal` collapses every failure into a default challenge, so the
  reason reaches the logs but not the user. Members have their own same-named nested copies.

## Input Validation
**FluentValidation** used throughout:
- Request models validated automatically via MVC integration
- Custom validators in each domain folder (e.g., `ViewModels/Document/Validators/`)

**Parameter Validation**:
```csharp
// Controllers validate IDs, keys before service calls
if (requestModel.Parent == null)
    return BadRequest(new ProblemDetailsBuilder()...);
```

## API Security
**CORS** - Configured in Umbraco.Web.UI (not this project)

**HTTPS Enforcement** - Configured in Umbraco.Web.UI

**Request Size Limits** - Configured for file uploads in Umbraco.Web.UI

**Security Headers** - Handled by Umbraco.Web.UI middleware

## Secrets Management
**No secrets in this project** - Configuration injected from parent application (Umbraco.Web.UI)

## Dependency Security
```bash
# Check vulnerable packages
dotnet list src/Umbraco.Cms.Api.Management package --vulnerable
```

## Security Anti-Patterns to Avoid
1. **Never bypass authorization checks** - All operations must authorize
2. **Never trust client validation** - Always validate on server
3. **Never expose stack traces** - ProblemDetails abstracts errors
4. **Never log sensitive data** - User passwords, tokens, API keys
