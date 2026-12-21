---
name: general-create-permission-source
description: Push permissions into the backoffice permission registry from runtime state, and add a scoped permission type with its evaluator when no existing type fits. Use when a feature must deny or allow verbs based on server data or state that changes (a feature flag or license the package loads, an approval flow locking documents), when permissions should apply per entity or per content type, or when the user says "add a permission source", "add a permission type", "add a permission evaluator", or "restrict X while Y". Not for gating UI with existing verbs — use the general-add-permission skill for that.
allowed-tools: Read, Write, Edit, Grep, Glob, Bash
---

# Create Permission Source

Push permissions into `umbPermissionRegistry` from a controller, and add a permission type with an evaluator when the permissions are scoped to something no existing type covers.

## Read before proceeding

- **[Permissions — Model](../../../docs/permissions.md#model)**, **[How the registry decides](../../../docs/permissions.md#how-the-registry-decides)** and **[Rules](../../../docs/permissions.md#rules)**

## What you need from the user

1. **Package path** and the **verbs** involved (existing constants, or declare them as in the `general-add-permission` skill, Step 1)
2. **Where the data comes from** — a context (`UMB_SERVER_CONTEXT`, `UMB_CURRENT_USER_CONTEXT`, a package's own context) and whether it loads asynchronously
3. **Scope** — decides the type:

| The permissions apply… | Type | Evaluator |
|---|---|---|
| Everywhere, e.g. while a license the package loads is missing | `UMB_GLOBAL_PERMISSION_TYPE` | none |
| Where a type that already has an evaluator applies, as denies | that type, for example `UMB_DOCUMENT_PERMISSION_TYPE` with `meta: { document: { unique } }` (the document and its descendants) | none: the existing evaluator applies them. Push only denies of that type's verbs; the type's owner pushes its allows |
| Per entity, with or without descendants, per content type, or any scope no existing type covers | your own type | read [references/permission-type-evaluator.md](references/permission-type-evaluator.md) after Step 2 |

When the state is per entity and loaded when needed, push one static permission of your own type without `meta` that names the verbs (in `deny` for a type that restricts, `allow` for one that grants), and let the evaluator decide per entity from contexts on the host or a shared, cached store.

Static verbs that no state changes are a `globalPermission` manifest, not a source — use the `general-add-permission` skill. Permissions admins assign in user groups, per entity included, are the `general-add-user-permission` skill.

## Step 1: Create the source controller

`{package-path}/permissions/{name}/{name}-permission-source.controller.ts`. `src/packages/core/server/environment-permission/environment-permission-source.controller.ts` is the reference for a `'global'` source.

```typescript
import { UMB_MY_CONTEXT } from '../../my.context-token.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { umbPermissionRegistry, type UmbPermission } from '@umbraco-cms/backoffice/permission';

const MY_PERMISSION_SOURCE_KEY = 'My.{Name}Permission';

export class UmbMy{Name}PermissionSourceController extends UmbControllerBase {
	constructor(host: UmbControllerHost) {
		super(host);

		this.consumeContext(UMB_MY_CONTEXT, (context) => {
			this.observe(
				context?.state,
				(state) => {
					if (state === undefined) return;
					umbPermissionRegistry.setSource(MY_PERMISSION_SOURCE_KEY, this.#createPermissions(state));
				},
				'_observeState',
			);
		});
	}

	#createPermissions(state: MyState): Array<UmbPermission> {
		// Map state to permissions. Return [] when nothing applies.
	}

	override destroy() {
		super.destroy();
		umbPermissionRegistry.removeSource(MY_PERMISSION_SOURCE_KEY);
	}
}
```

- **Key**: named like an alias, prefixed with the package (`Umb.` is core's).
- **Pending** (opt-in): until a source pushes, checks decide without it. When they must wait for its data instead, call `setSource(key, undefined)` first in the constructor. While any source is pending, every check of every verb stays undecided, so also resolve it when no provider answers:

  ```typescript
  umbPermissionRegistry.setSource(MY_PERMISSION_SOURCE_KEY, undefined);
  this.consumeContext(UMB_MY_CONTEXT, (context) => { /* as above */ })
  	.asPromise()
  	.catch(() => {
  		if (!this.#destroyed) umbPermissionRegistry.setSource(MY_PERMISSION_SOURCE_KEY, []);
  	});
  ```

  Set `#destroyed` in `destroy()`, so a late rejection doesn't add the source back.
- **Whole set**: each `setSource()` replaces what the source set before. The registry is app-wide, so never set a source from a workspace or another short-lived host. What to push follows [Rules](../../../docs/permissions.md#rules).
- **Deny reason**: `denyReason: { title: '#{area}_{key}Title', detail: '#{area}_{key}Detail' }`. Add the keys with the `general-add-localization` skill.

## Step 2: Create it for the backoffice's lifetime

In the package's `backofficeEntryPoint` — not a `globalContext`, which anyone can unregister:

```typescript
import { UmbMy{Name}PermissionSourceController } from './permissions/{name}/{name}-permission-source.controller.js';
import type { UmbEntryPointOnInit, UmbEntryPointOnUnload } from '@umbraco-cms/backoffice/extension-api';

let permissionSource: UmbMy{Name}PermissionSourceController | undefined;

export const onInit: UmbEntryPointOnInit = (host) => {
	permissionSource = new UmbMy{Name}PermissionSourceController(host);
};

export const onUnload: UmbEntryPointOnUnload = () => {
	permissionSource?.destroy();
};
```

## Step 3: Test

Test what the source pushes, not how the registry decides. Read its output with `umbPermissionRegistry.permissionsOfType(type)`.

- The permissions it pushes for each state, including `[]` when nothing applies
- It pushes again when the state changes, and `destroy()` removes it
- If it starts pending: `undefined` until the data arrives

## Checklist

- [ ] The type fits the scope (table above); a new type has an evaluator
- [ ] Source key is unique and prefixed with the package
- [ ] Allows only this package's verbs; into another owner's type, only denies of that type's verbs
- [ ] Pending only when checks must wait for the data, and resolved when no provider answers; `removeSource(key)` in `destroy()`
- [ ] Created by the `backofficeEntryPoint` and destroyed in `onUnload`
- [ ] Deny reasons use localization keys
- [ ] Where the verbs guard a server operation, the server enforces the same rule
- [ ] Tests added; `npm run compile` and the affected tests pass
