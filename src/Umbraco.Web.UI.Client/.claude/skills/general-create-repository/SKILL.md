---
name: general-create-repository
description: Create or extend a repository in the Umbraco backoffice. Covers detail (CRUD), item (batch lookup), collection (paginated list), and action-specific (publish, duplicate, move, etc.) repositories. Use when the user says "create a repository", "add a data source", or when a feature needs to fetch or post data. Each repository type has its own template — pick the right one based on the operation.
allowed-tools: Read, Write, Edit, Grep, Glob
---

# Create Repository

Create or extend a repository and its data source for an entity feature in the Umbraco backoffice.

## Foundational documentation

Read these before creating a repository — they define the conventions this skill builds on:

- **[Repositories](../../../docs/repositories.md)** — Repository categories, file structure, naming, extension registration, when to use which type
- **[Data Flow](../../../docs/data-flow.md)** — Full data flow chain, tryExecute, model mapping, store direction
- **[Detail Data Flow Example](../../../docs/data-flow-example.md)** — Every layer of a detail entity, from domain model to manifests
- **[Package Development](../../../docs/package-development.md)** — Folder conventions, vertical slices, public API rules

## What you need from the user

1. **Entity name** — singular, kebab-case (e.g., `webhook`, `document`, `data-type`)
2. **Repository type** — `detail`, `item`, `collection`, or `action-specific`
3. **Package path** — which package directory (e.g., `src/packages/webhook/webhook/`)

**Additional for action-specific:** 4. **Action name** — what the operation does (e.g., `duplicate`, `move-to`, `publishing`, `culture-and-hostnames`) 5. **Methods** — what operations the repository exposes

## Choosing the right type

See [Repositories — When to Create Which](../../../docs/repositories.md#when-to-create-which-repository-type) for the decision matrix.

## Templates

Each option below lists the files and steps; the file templates live in a reference file per repository type. Read the reference for your type before writing any file, and follow it step by step:

| Repository type | Templates |
|---|---|
| Detail | [references/detail-repository.md](references/detail-repository.md) |
| Item | [references/item-repository.md](references/item-repository.md) |
| Collection | [references/collection-repository.md](references/collection-repository.md) |
| Action-specific | [references/action-repository.md](references/action-repository.md) |

In the templates, `{entity}` is kebab-case, `{EntityName}` is PascalCase and `{ENTITY}` is UPPER_SNAKE_CASE.

**Important:** Find the actual generated API service name and method names by checking `@umbraco-cms/backoffice/external/backend-api`. The names in the templates are illustrative — the real generated service may differ.

---

## Option A: Detail Repository

The most common repository type. Handles full CRUD lifecycle with store caching.

### Prerequisites

- Entity type constant in `entity.ts`
- Detail model type in `types.ts` (must extend `UmbEntityModel` — needs `entityType` and `unique` fields)
- Generated API client available for the entity

### Files to create

```
{package-path}/repository/detail/
├── {entity}-detail.repository.ts
├── {entity}-detail.server.data-source.ts
├── {entity}-detail.store.ts
├── {entity}-detail.store.context-token.ts
├── constants.ts
└── manifests.ts
```

### Steps

Templates: [references/detail-repository.md](references/detail-repository.md).

1. Create store context token — `{entity}-detail.store.context-token.ts`
2. Create store — `{entity}-detail.store.ts`
3. Create server data source — `{entity}-detail.server.data-source.ts`
4. Create repository — `{entity}-detail.repository.ts`
5. Create constants — `constants.ts`
6. Create manifests — `manifests.ts`
7. Wire manifests into parent (below)

### Step 7: Wire manifests into parent

Import and spread in the parent module's `manifests.ts`:

```typescript
import { manifests as detailRepositoryManifests } from './repository/detail/manifests.js';

export const manifests: Array<UmbExtensionManifest> = [
	...detailRepositoryManifests,
	// ... other manifests
];
```

### Detail repository checklist

- [ ] Detail model type exists in `types.ts` with `entityType` and `unique` fields
- [ ] Entity type constant exists in `entity.ts`
- [ ] Store context token created
- [ ] Store class extends `UmbDetailStoreBase<T>`
- [ ] Data source implements `UmbDetailDataSource<T>` with all 5 methods
- [ ] Data source maps server types ↔ domain model in both directions
- [ ] Data source uses `tryExecute()` for all API calls
- [ ] Repository extends `UmbDetailRepositoryBase<T>`, passing data source class + store context
- [ ] Repository and store exported as `api` (for lazy-loading)
- [ ] Manifest aliases defined as constants
- [ ] Manifests registered with `type: 'repository'` and `type: 'store'`
- [ ] Manifests wired into parent module's `manifests.ts`

---

## Option B: Item Repository

For batch-fetching lightweight display info (name, icon, entity type) by unique IDs. Used by pickers, reference lists, and breadcrumbs.

### Prerequisites

- Item model type in `types.ts` (needs `unique` field)
- Generated API client with a batch/list endpoint

### Files to create

```
{package-path}/item/repository/
├── {entity}-item.repository.ts
├── {entity}-item.server.data-source.ts
├── {entity}-item.store.ts
├── {entity}-item.store.context-token.ts
├── constants.ts
└── manifests.ts
```

### Steps

Templates: [references/item-repository.md](references/item-repository.md).

1. Create item store context token — `{entity}-item.store.context-token.ts`
2. Create item store — `{entity}-item.store.ts`
3. Create item server data source — `{entity}-item.server.data-source.ts`
4. Create item repository — `{entity}-item.repository.ts`
5. Create constants and manifests — `constants.ts`, `manifests.ts`
6. Wire manifests into parent, as in [Option A Step 7](#step-7-wire-manifests-into-parent)

### Item repository checklist

- [ ] Item model type exists in `types.ts` with `unique` field
- [ ] Store context token, store class, data source, and repository created
- [ ] Data source extends `UmbItemServerDataSourceBase` with `getItems` and `mapper`
- [ ] Repository extends `UmbItemRepositoryBase<T>`
- [ ] Manifests registered and wired into parent

---

## Option C: Collection Repository

For paginated/filtered listings. No base class — implement the `UmbCollectionRepository` interface on `UmbRepositoryBase`.

### Files to create

```
{package-path}/collection/repository/
├── {entity}-collection.repository.ts
├── {entity}-collection.server.data-source.ts
└── manifests.ts
```

### Steps

Templates: [references/collection-repository.md](references/collection-repository.md).

1. Create collection server data source — `{entity}-collection.server.data-source.ts`
2. Create collection repository — `{entity}-collection.repository.ts`
3. Create manifests — `manifests.ts` (same shape as the detail repository manifest, without a store)
4. Wire manifests into parent, as in [Option A Step 7](#step-7-wire-manifests-into-parent)

### Collection repository checklist

- [ ] Collection filter model type defined
- [ ] Data source maps server response to collection item models
- [ ] Repository implements `UmbCollectionRepository` interface
- [ ] Manifests registered and wired into parent

---

## Option D: Action-Specific Repository

For domain operations that don't fit CRUD — publish, duplicate, move, sort, recycle bin, etc.

### Prerequisites

- Entity type constant
- Generated API client with the relevant endpoint

### Files to create

```
{package-path}/{action-location}/repository/
├── {entity}-{action}.repository.ts
├── {entity}-{action}.server.data-source.ts
├── types.ts                              # Optional — args/response types
└── manifests.ts
```

**Location rules:**

- Entity actions: `entity-actions/{action-name}/repository/`
- Bulk actions: `entity-bulk-actions/{action-name}/repository/`
- Domain sub-features: `{feature-name}/repository/` (e.g., `publishing/repository/`)

### Steps

Templates: [references/action-repository.md](references/action-repository.md).

1. Create types (if needed) — `types.ts`
2. Create server data source — `{entity}-{action}.server.data-source.ts`
3. Create repository — `{entity}-{action}.repository.ts`
4. Create manifests — `manifests.ts`
5. Wire manifests into parent, as in [Option A Step 7](#step-7-wire-manifests-into-parent)

### Action-specific repository checklist

- [ ] Args type defined (if the action has parameters beyond unique)
- [ ] Data source handles API call with `tryExecute()`
- [ ] Repository extends `UmbRepositoryBase` or `UmbControllerBase`
- [ ] Repository methods validate required arguments
- [ ] Success notification shown where appropriate
- [ ] Repository exported as `api` for lazy-loading
- [ ] Manifest registered and wired into parent

---

## Reference examples

See [Repositories — Reference Examples](../../../docs/repositories.md#reference-examples) for real implementations to study.
