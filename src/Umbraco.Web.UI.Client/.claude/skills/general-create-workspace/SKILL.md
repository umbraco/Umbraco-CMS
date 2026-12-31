---
name: general-create-workspace
description: Create a new workspace for an entity in the Umbraco backoffice. Supports two workspace types — default (simple, manifest-only, for root/listing pages) and routable (entity detail editing with create/edit flows). Use when the user says "create a workspace", "add a workspace for X", or "scaffold a workspace". For routable workspaces, the entity must already have a package, entity type, repository, and data source.
allowed-tools: Read, Write, Edit, Grep, Glob
---

# Create Workspace

Create a workspace in the Umbraco backoffice. Two workspace types are available:

- **Default workspace** — manifest-only, no custom code. For root pages, listing pages, settings.
- **Routable workspace** — custom context class with create/edit URL routing. For entity detail editing with full CRUD lifecycle.

## Foundational documentation

Read these before creating a workspace — they define the concepts this skill builds on:

- **[Workspaces](../../../docs/workspaces.md)** — Workspace kinds, base classes, extension types, save flow, route patterns, context token pattern, data management
- **[Entities](../../../docs/entities.md)** — Entity types and how `entityType` connects workspaces, trees and actions

## What you need from the user

1. **Workspace type** — `default` (root/listing) or `routable` (entity detail editing)
2. **Entity name** — singular, kebab-case (e.g., `webhook`, `data-type`, `language`)
3. **Package path** — which package directory (e.g., `src/packages/webhook/webhook/`)

**Additional for routable workspaces:**
4. **Has parent entity** — whether creation requires a parent (tree entities like data-type) or not (flat entities like webhook)
5. **Entity properties** — what observable properties the workspace should expose beyond `name` and `unique`

---

## Option A: Default Workspace

The simplest workspace. Just a manifest — no custom context class or element. The `default` kind provides `UmbDefaultWorkspaceContext` and `<umb-default-workspace>` automatically.

### Prerequisites

- Entity type constant in `entity.ts` (e.g., `UMB_WEBHOOK_ROOT_ENTITY_TYPE`)
- Workspace alias constant (e.g., `UMB_WEBHOOK_ROOT_WORKSPACE_ALIAS`)

### Files to create

Just a `manifests.ts` (can be in an existing manifests file or a new `workspace/` directory):

```typescript
import { UMB_{ENTITY}_ROOT_ENTITY_TYPE } from '../../entity.js';
import { UMB_{ENTITY}_ROOT_WORKSPACE_ALIAS } from './constants.js';
import { UMB_WORKSPACE_CONDITION_ALIAS } from '@umbraco-cms/backoffice/workspace';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'workspace',
		kind: 'default',
		alias: UMB_{ENTITY}_ROOT_WORKSPACE_ALIAS,
		name: '{EntityName} Root Workspace',
		meta: {
			entityType: UMB_{ENTITY}_ROOT_ENTITY_TYPE,
			headline: '#treeHeaders_{entityPlural}',
		},
	},
	// Optional: add a collection view to list child entities
	{
		type: 'workspaceView',
		kind: 'collection',
		alias: 'Umb.WorkspaceView.{EntityName}Root.Collection',
		name: '{EntityName} Root Collection Workspace View',
		meta: {
			label: 'Collection',
			pathname: 'collection',
			icon: 'icon-layers',
			collectionAlias: UMB_{ENTITY}_COLLECTION_ALIAS,
		},
		conditions: [
			{
				alias: UMB_WORKSPACE_CONDITION_ALIAS,
				match: UMB_{ENTITY}_ROOT_WORKSPACE_ALIAS,
			},
		],
	},
];
```

### Default workspace checklist

- [ ] Workspace alias constant defined
- [ ] Entity type constant defined
- [ ] Manifest has `kind: 'default'`, `meta.entityType`, and `meta.headline`
- [ ] Workspace views use `UMB_WORKSPACE_CONDITION_ALIAS` condition
- [ ] Manifests wired into parent module's `manifests.ts`

---

## Option B: Routable Workspace (Entity Detail)

For entity detail editing with create/edit URL routing, validation, save flow, and data management.

### Prerequisites

Before creating a routable workspace, the entity must already have:

- Entity type constants in `entity.ts` (constant + root entity type + workspace alias)
- Detail model type (e.g., `UmbWebhookDetailModel`) in `types.ts`
- Detail repository + data source + store (see [Data Flow](../../../docs/data-flow.md); create them with the `general-create-repository` skill)
- Repository manifest registered

Verify these exist before proceeding. If the package doesn't exist yet, use the `general-create-package` skill first.

### Files to create

```
{package-path}/workspace/
├── constants.ts                              # Re-export context token
├── {entity}-workspace.context-token.ts       # Typed context token
├── {entity}-workspace.context.ts             # Workspace context class
├── {entity}-workspace-editor.element.ts      # Editor shell element
├── manifests.ts                              # workspace + workspaceView + workspaceAction
└── views/
    └── {entity}-details-workspace-view.element.ts  # Main detail view
```

### Steps

Templates: [references/routable-workspace.md](references/routable-workspace.md). Read it before writing any file, and follow it step by step.

1. Create context token — `{entity}-workspace.context-token.ts` (see [Workspaces — Context Token Pattern](../../../docs/workspaces.md#context-token-pattern))
2. Create `constants.ts` — re-exports the context token
3. Create workspace context — `{entity}-workspace.context.ts`. Use Variant A (simple `create` route) for flat entities, Variant B (`create/parent/:entityType/:parentUnique`) when creation needs a parent (see [Workspaces — Route Patterns](../../../docs/workspaces.md#route-patterns))
4. Create editor element — `{entity}-workspace-editor.element.ts`
5. Create detail view element — `views/{entity}-details-workspace-view.element.ts`
6. Create manifests — `manifests.ts` (`workspace`, `workspaceView`, `workspaceAction`)
7. Wire manifests into parent module (below)

### Step 7: Wire manifests into parent module

Import and spread the workspace manifests in the parent module's `manifests.ts`:

```typescript
import { manifests as workspaceManifests } from './workspace/manifests.js';

export const manifests: Array<UmbExtensionManifest> = [
	...workspaceManifests,
	// ... other manifests
];
```

### Routable workspace checklist

- [ ] Context token file with correct discriminator (`getEntityType()` check)
- [ ] `constants.ts` re-exports context token
- [ ] Workspace context extends `UmbEntityNamedDetailWorkspaceContextBase`
- [ ] Workspace context exported as `api` (last line)
- [ ] Routes set up with `create` and `edit/:unique` paths
- [ ] If the entity has Create/Update permission verbs, `UmbEntityDetailWorkspacePermissionBridgeController` is created in the constructor and the workspace has a permission test (`general-add-permission` skill)
- [ ] `UmbWorkspaceIsNewRedirectController` used in create route
- [ ] Editor element uses `<umb-entity-detail-workspace-editor>` with `<umb-workspace-header-name-editable slot="header">`
- [ ] Editor element exports as `element` and declared on `HTMLElementTagNameMap`
- [ ] View element implements `UmbWorkspaceViewElement`
- [ ] View element exports as `element` and declared on `HTMLElementTagNameMap`
- [ ] Manifests include `workspace`, `workspaceView`, and `workspaceAction`
- [ ] All view/action manifests use `UMB_WORKSPACE_CONDITION_ALIAS` condition
- [ ] Workspace manifests wired into parent module's `manifests.ts`
- [ ] Back path constant set correctly in editor element
