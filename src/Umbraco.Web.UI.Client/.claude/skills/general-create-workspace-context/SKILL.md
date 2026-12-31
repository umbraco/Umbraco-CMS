---
name: general-create-workspace-context
description: Add a capability to an existing workspace through a `workspaceContext` extension, without changing the workspace's own code. Use when a feature (publishing, permissions, guards, keyboard shortcuts, extra state) should run inside one or more workspaces, when the user says "add a workspace context", "extend the X workspace", or "make this work in the document and block workspaces", or when you are tempted to add feature logic to another package's workspace context class.
allowed-tools: Read, Write, Edit, Grep, Glob
---

# Create Workspace Context

Register a `workspaceContext` extension that is created when a target workspace opens. The workspace itself is not edited.

## Foundational documentation

- **[Workspaces — Workspace Context Extensions](../../../docs/workspaces.md#workspace-context-extensions-modularity--reuse)** — Why the pattern exists, package boundary rules, reuse patterns
- **[Context API — Creating a Context](../../../docs/context-api.md#creating-a-context)** — Token anatomy and when to reuse a context alias

## What you need from the user

1. **Feature name** — kebab-case (e.g., `publishing`, `property-value-user-permission`)
2. **Owning package path** — the package that owns the *feature*, not the workspace's package
3. **Target workspace alias(es)** — e.g., `UMB_DOCUMENT_WORKSPACE_ALIAS`, `UMB_BLOCK_WORKSPACE_ALIAS`
4. **Shape** — does other code (actions, views, elements) call into it?
   - **Yes → context**: extends `UmbContextBase` and provides a token
   - **No, it only adds behaviour → controller**: extends `UmbControllerBase`, no token

## Files to create

```
{package-path}/{feature}/workspace-context/
├── manifests.ts
├── {feature}.workspace-context.ts          # or {feature}.controller.ts for the controller shape
├── {feature}.workspace-context.token.ts    # context shape only
└── constants.ts                            # context shape only — re-exports the token
```

## Step 1: Manifest

One registration per target workspace. The condition scopes it; the owning package registers it.

```typescript
import { UMB_WORKSPACE_CONDITION_ALIAS } from '@umbraco-cms/backoffice/workspace';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'workspaceContext',
		alias: 'Umb.WorkspaceContext.{Entity}.{Feature}',
		name: '{Entity} {Feature} Workspace Context',
		api: () => import('./{feature}.workspace-context.js'),
		conditions: [{ alias: UMB_WORKSPACE_CONDITION_ALIAS, match: UMB_{ENTITY}_WORKSPACE_ALIAS }],
	},
];
```

To reach several workspaces, add one entry per workspace. When each needs a different way to reach its workspace's data, put the shared logic in an abstract base class and give each registration a small subclass. `src/packages/documents/documents/user-permissions/document-property-value/workspace-context/` does this for the document and block workspaces.

## Step 2a: Context shape

Token — read the existing tokens on the target workspace first (see [Context API — Looking Up a Token](../../../docs/context-api.md#looking-up-a-token)) and choose between a new context alias and reusing the workspace's alias with a discriminator:

```typescript
import type { Umb{Entity}{Feature}WorkspaceContext } from './{feature}.workspace-context.js';
import { UmbContextToken } from '@umbraco-cms/backoffice/context-api';

export const UMB_{ENTITY}_{FEATURE}_WORKSPACE_CONTEXT = new UmbContextToken<Umb{Entity}{Feature}WorkspaceContext>(
	'Umb{Entity}{Feature}WorkspaceContext',
);
```

Context class — consume the parent workspace context with its most specific token, once:

```typescript
import { UMB_{ENTITY}_{FEATURE}_WORKSPACE_CONTEXT } from './{feature}.workspace-context.token.js';
import { UMB_{ENTITY}_WORKSPACE_CONTEXT } from '../../workspace/constants.js';
import { UmbContextBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

export class Umb{Entity}{Feature}WorkspaceContext extends UmbContextBase {
	#workspaceContext?: typeof UMB_{ENTITY}_WORKSPACE_CONTEXT.TYPE;

	constructor(host: UmbControllerHost) {
		super(host, UMB_{ENTITY}_{FEATURE}_WORKSPACE_CONTEXT);

		this.consumeContext(UMB_{ENTITY}_WORKSPACE_CONTEXT, (context) => {
			this.#workspaceContext = context;
			// observe workspace state here
		});
	}
}

export { Umb{Entity}{Feature}WorkspaceContext as api };
```

`constants.ts`:

```typescript
export * from './{feature}.workspace-context.token.js';
```

If the context implements a capability core already defines (e.g. `UmbPublishableWorkspaceContext` in `src/packages/core/workspace/contexts/tokens/`), implement that interface so generic actions can use it.

## Step 2b: Controller shape

```typescript
import { UMB_{ENTITY}_WORKSPACE_CONTEXT } from '../../workspace/constants.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

export class Umb{Entity}{Feature}WorkspaceController extends UmbControllerBase {
	constructor(host: UmbControllerHost) {
		super(host);
		this.consumeContext(UMB_{ENTITY}_WORKSPACE_CONTEXT, (context) => {
			// apply rules, guards, observers
		});
	}
}

export { Umb{Entity}{Feature}WorkspaceController as api };
```

## Step 3: Wire up

- Spread `manifests` into the module's `manifests.ts`.
- Context shape: export the token (and any public types) from the module's `index.ts`, so other packages consume it through the public API.

## Reference implementations

- Context, own repository and actions: `src/packages/documents/documents/publishing/workspace-context/`
- Controller, registered for two workspaces: `src/packages/documents/documents/allow-edit-invariant-from-non-default/`
- Kind-based: `workspaceContext` with `kind: 'menuStructure'` in `src/packages/*/menu/manifests.ts`

## Checklist

- [ ] Registered by the package that owns the feature
- [ ] One manifest entry per target workspace, each with `UMB_WORKSPACE_CONDITION_ALIAS`
- [ ] Parent workspace context consumed once, with the most specific token
- [ ] Class exported as `api`
- [ ] Context shape: token re-exported from `constants.ts` and the module's `index.ts`
- [ ] Nothing imported from another package's internal files
- [ ] Compiles: `npm run compile`
