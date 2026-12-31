# Versioning an Endpoint the Backoffice Calls

[← Umbraco.Cms.Api.Management](../CLAUDE.md)

This is rule 3 of the [API Response & Endpoint Conventions](../CLAUDE.md#api-response--endpoint-conventions).

## Pin the Operation ID with a Route `Name`

Operation IDs are generated from the route by `OperationIdHandler`, and a non-default
`[MapToApiVersion]` is appended to them — so bumping an endpoint to `1.1` would rename the
generated client method (`putDocumentByIdValidate` → `putDocumentByIdValidate11`) and churn every
call site in the backoffice. The backoffice always calls the latest version, so the version in the
method name carries no information.

Give the **latest** version an explicit name matching what the unversioned route would have
produced:

```csharp
[HttpPut("{id:guid}/validate", Name = "PutDocumentByIdValidate")]
[MapToApiVersion("1.1")]
```

## Rules

- Only the **latest** version gets the unversioned name. Older versions keep their generated
  (version-suffixed) IDs — **except at the default version (`1.0`), which is never suffixed**.
  An older `1.0` action therefore generates the very name you are pinning, so it needs an
  explicit versioned name of its own at the same time:

  ```csharp
  [HttpPut("{id:guid}/validate", Name = "PutDocumentByIdValidate1_0")]
  [MapToApiVersion("1.0")]
  ```

- **Two versions must never carry the same ID** — duplicate operation IDs break OpenAPI
  generation, and ASP.NET Core will not catch the clash, since route names are only unique when
  both are explicit. `OpenApiDocumentTests` guards `OpenApi.json` against it. When moving the
  name to a new version, remove it from the old one, which deliberately renames the old
  operation.
- Match the generated convention (`{HttpMethod}{Path}By{Param}...`) rather than inventing a
  name, or the API surface ends up a mix of styles.
- Update `OpenApi.json` and regenerate the backoffice client afterwards (see [Updating `OpenApi.json`](../CLAUDE.md#updating-openapijson)).

Operation ID generation itself lives in Api.Common: see [OpenAPI and Serialization](../../Umbraco.Cms.Api.Common/docs/openapi-and-serialization.md).

## Runtime compatibility across releases

A browser keeps running the backoffice bundle it loaded until it reloads. During a rolling upgrade ([rolling upgrades](../../../docs/rolling-upgrades.md)), that bundle talks to a newer release after a slot swap, or to a mix of releases in a farm without sticky sessions.

So within a major, the API must keep serving an **already-loaded older client**:

- Don't remove or rename endpoints, request or response properties, or enum values that client sends or expects.
- Don't make an existing request property required.
- Where a newer client calls a new endpoint that an older server in the same farm may answer, handle the 404 gracefully.

The backoffice OpenIddict application is created or updated at startup by every instance (`BackOfficeApplicationManager`). Changes to its descriptor (permissions, redirect URIs, client type) must be additive, so that the definition each release writes works for both.
