# Data Flow & API Integration

[← Umbraco Backoffice](../CLAUDE.md) | [← Monorepo Root](../../../CLAUDE.md)

How data moves between the server and UI components. This covers the internal implementation pattern using base classes — the same pattern used across all entity types in the backoffice. For how repositories are categorized, organized, and structured across features, see [Repositories](./repositories.md).

---

## The Data Flow Chain

```
Element ──observe()──> Workspace Context ──> Repository ──> Data Source ──> Generated API Client ──> Server
   ↑                        ↑                    ↑
   └── @state updates ──────┘                    │
                                                 ↓
                                              Store (cache)
```

Each layer has a single responsibility:

| Layer | Responsibility |
|-------|---------------|
| **Element** | Renders UI, handles user input |
| **Context** | Coordinates data and lifecycle for a feature |
| **Repository** | Orchestrates data source + store |
| **Data Source** | Maps between server API and domain models |
| **Store** | Caches entities, provides observables (see note below) |
| **Generated Client** | Typed HTTP calls from OpenAPI spec |

Each layer has domain-specific base classes depending on the type of data operation (detail CRUD, item listing, collection, tree, etc.). See [Repositories](./repositories.md) for a complete guide to all repository categories and when to use each.

### Store Direction

Stores are being phased out. Only **Detail Store** and **Item Store** remain in active use. Do not introduce new store types. New features should manage state within the context/workspace layer instead, using observable state classes directly. The existing detail and item stores will be addressed in a future version.

---

## Generated API Client

API clients are auto-generated from the backend OpenAPI specification.

### Generation

```bash
npm run generate:server-api
```

This reads `src/packages/core/openapi-ts.config.ts` and outputs typed service classes and models to `src/packages/core/backend-api/`, from the Management API's committed `OpenApi.json`.

A package whose API is **not** part of the Management API document generates its own from its own committed schema, through an `openapi-ts.config.ts` beside its `package.json` and a package-local `generate:server-api` script. Generate only what is needed: for a single endpoint the models alone are enough, and calling `umbHttpClient` directly avoids vendoring a second copy of the hey-api fetch runtime. `search-management` does this for the Examine provider.

### Usage

Generated services are imported from the `external/backend-api` subpath:

```typescript
import { WebhookService } from '@umbraco-cms/backoffice/external/backend-api';
import type { CreateWebhookRequestModel } from '@umbraco-cms/backoffice/external/backend-api';
```

**Never call generated services directly from elements or contexts.** Always go through a data source and repository.

### When there is no generated service

Not every endpoint has one. An API outside the Management API document may generate only its models, and some have no generated output at all. Where no typed service exists, call `umbHttpClient` directly — it is the same pre-configured client the generated services use, so it carries the back-office cookie configuration and the response interceptors.

Type the call from whatever the generator did produce, so the schema still backs it:

```typescript
umbHttpClient.get<GetDocumentResponses, GetDocumentErrors, true>({
	url: DOCUMENT_URL, // typed as GetDocumentData['url'], so a path change is a compile error
	path: { indexAlias, documentKey } satisfies GetDocumentData['path'],
});
```

Pass `true` as the third type argument. The generated services default `ThrowOnError` to `true` to match the client's own config, but the bare verb methods default to `false`, which widens the result to include a branch without `data`.

This stays behind a repository like any other call; it is the transport that differs, not the layering. `search-management/examine` does this for the Examine provider's own API, and `Umbraco.Web.UI.Login` goes further still, calling `fetch` directly from its auth repository because it has no generated client at all.

---

## Caching & Request Deduplication

Caching and request deduplication live **between the data source and the API client** — not in the repository or context. This is the layer that knows the API transport details needed to deduplicate and cache effectively.

```
Data Source ──> Request Manager ──> Generated API Client
                   ├─ Data cache: returns cached items immediately
                   ├─ Inflight cache: deduplicates concurrent requests for the same data
                   └─ Server event sync: invalidates cache when the server broadcasts changes
```

The `management-api` package provides base classes for this: `UmbManagementApiItemDataRequestManager` handles the caching/deduplication logic, and concrete implementations wire it to a specific API endpoint and cache instance. See the document, media, and member item data sources for examples.

This pattern is specific to the Management API transport. Other data sources (e.g., a custom API or offline source) would implement their own caching strategy in the same position — between data source and transport.

---

## tryExecute

The standard wrapper for all API calls. Handles errors, shows notifications, and returns a `{ data, error }` tuple — never throws.

```typescript
import { tryExecute } from '@umbraco-cms/backoffice/resources';

const { data, error } = await tryExecute(
	this.#host,
	WebhookService.getWebhookById({ path: { id: unique } }),
);

if (error || !data) {
	return { error };
}
```

**Parameters:**
- `host` — Controller host (for notification context access)
- `promise` — The API call promise
- `opts?` — Optional: `{ abortSignal?, disableNotifications? }`

**Behavior:**
- Returns `{ data }` on success
- Returns `{ error }` on failure (never throws)
- Automatically shows error notifications to the user
- Silently handles 401/403/404 (UI is expected to handle these)
- Returns `{ error: UmbCancelError }` without a notification as soon as `abortSignal` aborts, or when the request rejects with an `AbortError` or a `TimeoutError` (from `AbortSignal.timeout()`). A request aborted with a custom reason rejects with that reason, which is reported as an error unless the signal is also passed as `abortSignal`. Pass the same signal to the request (for example `umbHttpClient.get({ url, signal })`) to stop the fetch itself

---

## Client-Side Models

All layers above the data source work exclusively with **client-side domain models** — never with types from external systems (generated API types, third-party SDK types, etc.). The data source is the boundary where external types are mapped to client-side models and vice versa.

**Why:** External models are shaped by their system's concerns (API versioning, serialization format, naming conventions). Client-side models are shaped by what the UI needs. Coupling the UI to external models means changes in any external system ripple through the entire frontend.

**What to map:**

| External concept | Client-side convention |
|-----------------|----------------------|
| `id`, `key`, `path`, `isoCode`, or any identifier | `unique` (standardized across all models) |
| Entity classification | `entityType` (attached to models that represent entities) |
| Server-specific field names | Domain-appropriate property names |
| Nullable server fields with defaults | Resolved to concrete values where possible |

**Where mapping happens:** Only in data sources. The data source reads external types, constructs a client-side model, and returns it. On writes, it does the reverse — takes a client-side model and constructs the external request type.

```typescript
// Data source maps server response → client-side model
const model: UmbMyEntityDetailModel = {
    entityType: UMB_MY_ENTITY_ENTITY_TYPE,
    unique: data.id,        // server "id" → client "unique"
};
```

**Rule:** If generated API types (`CreateXRequestModel`, `XResponseModel`, etc.) appear in a repository, context, or element import — the data source mapping layer is missing or incomplete.

---

## Key Rules

1. **Never call generated API services directly from elements or contexts** — always go through data source → repository
2. **Always use `tryExecute()` for API calls** — it handles errors and notifications
3. **Data sources are the only layer that knows about external types** — they map between external system types and client-side domain models. No other layer should import or reference generated API types.
4. **All return values use `{ data, error }` tuples** — never throw from async data operations
5. **Export as `api` from repositories** — classes bound to a manifest use `export { ClassName as api }`, which enables lazy-loading via `api: () => import(...)`
6. **Do not introduce new store types** — stores are being phased out. Manage state in the context layer using observable state classes directly
