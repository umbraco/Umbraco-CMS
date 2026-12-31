# Umbraco.Cms.Api.Management

[← Repository root](../../CLAUDE.md)

RESTful API for Umbraco backoffice operations. Manages content, media, users, and system configuration through OpenAPI-documented endpoints.

**Project**: `Umbraco.Cms.Api.Management`
**Type**: ASP.NET Core Web API Library
**Files**: 1,317 C# files across 54+ controller domains

**REST API Library** - Plugged into Umbraco.Web.UI, provides the Management API surface for backoffice operations. Shared API infrastructure (OpenAPI handlers, serialization, OpenIddict) lives in [Umbraco.Cms.Api.Common](../Umbraco.Cms.Api.Common/CLAUDE.md).

---

## Read Before Acting

| Before you... | Read or use |
|---|---|
| Add an endpoint, or change a controller, view model or factory | [docs/adding-endpoints.md](docs/adding-endpoints.md) and [API Response & Endpoint Conventions](#api-response--endpoint-conventions) |
| Change controllers, routes, or request/response models | [Updating `OpenApi.json`](#updating-openapijson) and the `umb-update-openapi` skill |
| Add a new API version to an endpoint the backoffice calls | [docs/versioning.md](docs/versioning.md) |
| Add authorization checks, or work on login and external logins | [docs/security.md](docs/security.md) and [Api.Common: OpenIddict authentication](../Umbraco.Cms.Api.Common/docs/openiddict-authentication.md) |
| Add or change a SignalR hub | [docs/architecture.md: SignalR for real-time](docs/architecture.md#signalr-for-real-time) |
| Build the project, or write and run its tests | [docs/build-and-test.md](docs/build-and-test.md) |
| Work on publishing with descendants, media upload, external logins or file-system trees | [docs/known-issues.md](docs/known-issues.md) |
| Change a public type, constructor, method or interface | [/docs/breaking-changes.md](../../docs/breaking-changes.md) |

---

## API Response & Endpoint Conventions

These are firm design rules for this API. Prefer an extra round-trip over bending them.

1. **Create/update (and other mutation) endpoints must not return the changed entity.**
   A `POST`/`PUT`/`PATCH` that mutates state returns only status (e.g. `Ok()`, or `CreatedAtId`
   with the new id/`Location`) — never the updated entity in the body. Clients that need the
   resulting representation issue a separate `GET`. This keeps mutation endpoints minimal and
   avoids clients depending on server-computed fields sneaking back through a write.
   - **Why it matters**: server-computed state can differ from what the client optimistically
     expects (e.g. enabling a never-logged-in user leaves them `Inactive`, not `Active`).
     The correct fix is a read-back, not returning state from the mutation.
   - **Batch read-back**: when a client just mutated N entities and needs their fresh state,
     add/use a bulk retrieval endpoint rather than N single `GET`s. Pattern:
     `GET {resource}/batch?id=...&id=...` returning `BatchResponseModel<TResponseModel>`
     (see `BatchDataTypesController`, `BatchUsersController`). The batch controller lives under
     the resource's normal controller base so it carries the **same authorization** as the
     single-item `GET` (section access + per-resource checks).
     Exception: a batch endpoint for a resource that other sections render as references may use a
     broader section policy covering those sections, provided it filters every requested id through
     per-resource permission checks (see `BatchElementsController`).

2. **Do not add data to item endpoints (`/item/{resource}`).**
   Item endpoints (`Item*Controller`, used to hydrate pickers/lists) sit on
   `ManagementApiControllerBase` with only `BackOfficeAccess` — deliberately looser
   authorization than the section-scoped, per-resource `GET`s. Any authenticated backoffice
   user can call them. Never widen an item response model with fields that require stricter
   authorization to see (state, permissions, sensitive/computed data) — that leaks information
   past the resource's real authorization boundary. Put such fields on the properly-authorized
   detail or batch endpoint instead.

3. **Versioning an endpoint the backoffice calls: pin the operation ID with a route `Name`.**
   The rules and examples are in [docs/versioning.md](docs/versioning.md).

---

## OpenAPI

### Updating `OpenApi.json`

The project embeds a pre-generated `OpenApi.json` (1.3MB). When a PR changes Management API controllers or models, the `OpenApi.json` file in the Management API project must be updated, along with the generated backoffice client that is derived from it.

With the Umbraco instance running locally (in a non-Production environment — Swagger isn't mapped in Production):

```bash
npm --prefix src/Umbraco.Web.UI.Client run generate:openapi
npm --prefix src/Umbraco.Web.UI.Client run generate:server-api
```

The first fetches the document from `/umbraco/openapi/management.json` byte-for-byte into `src/Umbraco.Cms.Api.Management/OpenApi.json`; the second regenerates the hey-api client from that committed file. Both results must be committed together.

They are two separate commands on purpose. The client generator only ever reads the committed schema — never a running site — so the schema and the client it produced always land in the same commit.

The `umb-update-openapi` skill wraps this: it starts and stops a backend for you if one isn't already running, and explains the diff. Reach for it when you want the whole round trip handled.

**Important**: The fetch is byte-for-byte on purpose, so the endpoint stays the source of truth. Don't reformat the result — commit only the substantive changes, not IDE-applied formatting (whitespace, reordering, etc.). Extraneous formatting diffs make PRs harder to review and merge-ups more error-prone.

---

## Important Files

- **Project file**: `src/Umbraco.Cms.Api.Management/Umbraco.Cms.Api.Management.csproj`
- **Composer**: `src/Umbraco.Cms.Api.Management/ManagementApiComposer.cs` (DI entry point)
- **Routing**: `src/Umbraco.Cms.Api.Management/Routing/BackOfficeAreaRoutes.cs`
- **OpenAPI Spec**: `src/Umbraco.Cms.Api.Management/OpenApi.json` (embedded, 1.3MB)
- **Base Controllers**: See `Umbraco.Cms.Api.Common` project

### Configuration
No appsettings in this library - all configuration from parent app (Umbraco.Web.UI):
- OpenIddict settings
- CORS settings
- File upload limits

### API Endpoints
Base path: `/umbraco/management/api/v1/`

Examples:
- `POST /umbraco/management/api/v1/document` - Create document
- `GET /umbraco/management/api/v1/document/{id}` - Get document by key
- `PUT /umbraco/management/api/v1/document/{id}` - Update document
- `DELETE /umbraco/management/api/v1/document/{id}` - Delete document

Full spec: See OpenApi.json or Swagger UI at `/umbraco/openapi/`

---

## Docs

| Doc | Covers |
|---|---|
| [docs/architecture.md](docs/architecture.md) | Technologies, project structure, dependencies, design patterns and the reasons behind them, SignalR hubs, limitations, performance |
| [docs/adding-endpoints.md](docs/adding-endpoints.md) | Controller naming and patterns, error handling with `Attempt` and ProblemDetails, the add-an-endpoint workflow, quality gates, common pitfalls |
| [docs/versioning.md](docs/versioning.md) | Versioning an endpoint the backoffice calls without renaming its generated client method |
| [docs/security.md](docs/security.md) | Authorization policies, external login providers, input validation, security anti-patterns |
| [docs/build-and-test.md](docs/build-and-test.md) | Project build and test commands, test locations and focus |
| [docs/known-issues.md](docs/known-issues.md) | Domain edge cases, known gotchas, code smells, technical debt |

## Getting Help
- **API Common Docs**: [Umbraco.Cms.Api.Common](../Umbraco.Cms.Api.Common/CLAUDE.md) (shared API patterns)
- **Core Docs**: [Umbraco.Core](../Umbraco.Core/CLAUDE.md) (domain architecture)
- **Official Docs**: https://docs.umbraco.com/umbraco-cms/reference/management-api
