# Adding Endpoints

[← Umbraco.Cms.Api.Management](../CLAUDE.md)

Every endpoint must also follow the [API Response & Endpoint Conventions](../CLAUDE.md#api-response--endpoint-conventions).

## Controller Patterns

**Controller Naming** (line examples from CreateDocumentController.cs:16):
```csharp
[ApiVersion("1.0")]
public class CreateDocumentController : CreateDocumentControllerBase
```
- Pattern: `{Verb}{Entity}Controller` (e.g., `CreateDocumentController`, `UpdateMediaController`)
- Base class: `{Verb}{Entity}ControllerBase` for shared logic
- **Critical**: One operation per controller (not one controller per resource)

**Async Naming** - All async methods use `Async` suffix consistently:
```csharp
await _contentEditingService.CreateAsync(model, CurrentUserKey(_backOfficeSecurityAccessor));
```

**Factory Pattern Usage** (line 44):
```csharp
ContentCreateModel model = _documentEditingPresentationFactory.MapCreateModel(requestModel);
```
- ViewModels → Domain: `Map{Operation}Model(requestModel)`
- Domain → ViewModels: Factory classes in `Factories/` folder

**ControllerBase Helper Methods** (inherited from `ManagementApiControllerBase` in Api.Common):
- `CreatedAtId<TController>(expression, id)` - Returns 201 with Location header
- `ContentEditingOperationStatusResult(status)` - Maps status enum to ProblemDetails
- `CurrentUserKey(accessor)` - Gets current user from security context

**Authorization Pattern** (all controllers):
```csharp
private readonly IAuthorizationService _authorizationService;
// Check permissions in action, not via [Authorize] attribute
```

How policies and `IAuthorizationService` fit together: [Security](security.md#authentication--authorization).

## Error Handling

### Operation Status Pattern
Controllers use `Attempt<TResult, TStatus>` with strongly-typed status enums:
```csharp
Attempt<ContentCreateResult, ContentEditingOperationStatus> result =
    await _contentEditingService.CreateAsync(model, userKey);

return result.Success
    ? CreatedAtId<ByKeyDocumentController>(controller => nameof(controller.ByKey), result.Result.Content!.Key)
    : ContentEditingOperationStatusResult(result.Status); // Maps to ProblemDetails
```

**Status Enums** (from Core):
- `ContentEditingOperationStatus` - InvalidParent, NotFound, NotAllowed, etc.
- `UserOperationStatus` - UserNameIsNotEmail, DuplicateUserName, etc.
- Each enum value maps to specific HTTP status + ProblemDetails type

### ProblemDetails
All errors return RFC 7807 ProblemDetails via helper methods in base controllers:
- 400 Bad Request: Validation failures, invalid operations
- 403 Forbidden: Authorization failures
- 404 Not Found: Resource not found
- 409 Conflict: Duplicate operations

The builder itself is in Api.Common: [Customizing Problem Details](../../Umbraco.Cms.Api.Common/docs/openapi-and-serialization.md#customizing-problem-details).

### Critical Logging Points
1. **Authorization failures** - Logged by AuthorizationService
2. **Service operation failures** - Logged in Infrastructure layer services
3. **External login errors** - BackOfficeSignInManager (Security/)

## When to Add a New Endpoint

**Decision Points**:
1. Does the operation fit an existing controller domain? (Document, Media, User, etc.)
2. Is this a new CRUD operation or a custom action?
3. Does this require new authorization policies?

**Workflow**:
1. **Create Controller** in appropriate `Controllers/{Domain}/` folder
   - Follow naming: `{Verb}{Entity}Controller`
   - Inherit from domain-specific base controller or `ManagementApiControllerBase`

2. **Define ViewModels** in `ViewModels/{Domain}/`
   - Request model (e.g., `CreateDocumentRequestModel`)
   - Response model (if not reusing existing)

3. **Create or Update Factory** in `Factories/`
   - Map request ViewModel → domain model
   - Map domain result → response ViewModel

4. **Authorization** - Check required permissions in controller action
   - Use `IAuthorizationService.AuthorizeAsync()`

5. **Service Layer** - Call Core services (from `Umbraco.Core.Services`)
   - Handle `Attempt<>` results
   - Map status to HTTP status codes

6. **OpenAPI Annotations**:
   - `[ApiVersion("1.0")]`
   - `[MapToApiVersion("1.0")]`
   - `[ProducesResponseType(...)]` for all status codes

7. **Testing**:
   - Unit test controller logic
   - Integration test end-to-end flow

8. **Update OpenApi.json** (if needed for client generation) — see [Updating `OpenApi.json`](../CLAUDE.md#updating-openapijson)

## Quality Gates Before PR
1. All tests pass
2. Code formatted (`dotnet format`)
3. No new warnings (check suppressed warnings list in .csproj:23)
4. OpenAPI schema valid (check at `/umbraco/openapi/`)
5. Authorization tested (unit + integration tests)

## Common Pitfalls
1. **Forgetting authorization checks** - Every operation must authorize
2. **Inconsistent status code mapping** - Use base controller helpers
3. **Large factory classes** - Split by operation if >500 lines
4. **Missing ProducesResponseType** - Breaks OpenAPI client generation
5. **Not handling Attempt failures** - Always check `result.Success`
6. **Returning the entity from a mutation** - Create/update endpoints return status only; the client does a follow-up `GET` (or `{resource}/batch` for many). See [API Response & Endpoint Conventions](../CLAUDE.md#api-response--endpoint-conventions).
7. **Widening item endpoints** - Never add authorization-sensitive fields to `/item/{resource}` responses; they have looser auth. See [API Response & Endpoint Conventions](../CLAUDE.md#api-response--endpoint-conventions).
