---
name: general-add-permission
description: Gate backoffice UI with permission verbs through the permission registry. Covers declaring a package's verbs, allowing them with a `globalPermission` manifest, hiding entity actions, workspace actions, collection actions and other extensions with `Umb.Condition.Permission`, checking verbs from code, and making an entity-detail workspace read-only or forbidden. Use when the user says "hide X unless the user may Y", "show this header app or dashboard only while the user may do X", "respect environment permissions for X", "add Create/Update/Delete permissions to X", "gate this action", or moves a manifest off a condition deprecated in favour of `Umb.Condition.Permission`.
allowed-tools: Read, Write, Edit, Grep, Glob, Bash
---

# Add Permission

Gate a feature's UI with permission verbs. For pushing permissions from runtime state, or a scoped permission type, use the `general-create-permission-source` skill instead.

## Read before proceeding

- **[Permissions — How the registry decides](../../../docs/permissions.md#how-the-registry-decides)**, **[`permitted` is three-valued](../../../docs/permissions.md#permitted-is-three-valued)** and **[Choosing an approach](../../../docs/permissions.md#choosing-an-approach)**

## What you need from the user

1. **Package path** — e.g. `src/packages/webhook/webhook/`
2. **Verbs** — whether they guard a server operation. If they do, they match the server's strings exactly (`PermissionVerbs` / `Constants.Permissions.Entities`, or an `IAction.ActionLetter`). If not, name them like aliases with the package's prefix.
3. **What decides** — pick the approach from [Choosing an approach](../../../docs/permissions.md#choosing-an-approach). It decides Step 2:
   - Nothing, or app-wide state an existing condition expresses: a `globalPermission` manifest (Step 2).
   - Admins, in user groups: use the `general-add-user-permission` skill, which comes back here for Steps 3–6.
   - Package state or where it is checked: use the `general-create-permission-source` skill, then come back for Steps 3–6.
4. **What to gate** — the manifests, code checks and workspaces that need the verbs.

## Step 1: Declare the verbs

Skip if `{package-path}/permissions/constants.ts` already exports them.

```typescript
// {package-path}/permissions/constants.ts
export const UMB_{RESOURCE}_PERMISSION_CREATE = 'Umb.{Resource}.Create';
export const UMB_{RESOURCE}_PERMISSION_UPDATE = 'Umb.{Resource}.Update';
export const UMB_{RESOURCE}_PERMISSION_DELETE = 'Umb.{Resource}.Delete';
```

Re-export them from the package's `constants.ts` so other packages import them from the public module.

## Step 2: Allow the verbs

Only for the `globalPermission` approach (see "What decides").

```typescript
// {package-path}/permissions/manifests.ts
import {
	UMB_{RESOURCE}_PERMISSION_CREATE,
	UMB_{RESOURCE}_PERMISSION_DELETE,
	UMB_{RESOURCE}_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.{Resource}',
		name: '{Resource} Global Permission',
		meta: { allow: [UMB_{RESOURCE}_PERMISSION_CREATE, UMB_{RESOURCE}_PERMISSION_UPDATE, UMB_{RESOURCE}_PERMISSION_DELETE] },
	},
];
```

Spread these manifests in the package's `manifests.ts`. To allow the verbs only under app-wide state, such as outside production mode, add that condition to the manifest; [Choosing an approach](../../../docs/permissions.md#choosing-an-approach) says which conditions can be met there. **Land them in the same change as Step 3**: a verb checked with `Umb.Condition.Permission` and allowed by nothing is denied everywhere, so every gated action disappears.

## Step 3: Gate manifests

Add the condition to every manifest that performs the operation — entity actions, bulk actions, create options, tree and collection create actions, workspace actions, folder actions.

```typescript
import { UMB_{RESOURCE}_PERMISSION_DELETE } from '../permissions/constants.js';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

conditions: [{ alias: UMB_PERMISSION_CONDITION_ALIAS, allOf: [UMB_{RESOURCE}_PERMISSION_DELETE] }],
```

- Gate on exactly the verbs the server requires for the endpoint the action calls; verbs checked on the same entity go together in `allOf`. The server checks two kinds, and an endpoint can need both:
  - Environment permissions: `[RequiresPermissionsFor]` on the controller works the verb out from the HTTP method, and `[RequiresPermissions([...])]` on an action replaces it. The client allows these verbs with a `globalPermission` manifest, and the environment can deny them.
  - User permissions, checked in code, for example `ContentPermissionResource.WithKeys(Action*.ActionLetter, …)` for documents, sometimes on more than one entity. The user group allows these verbs. Gate each verb on the host where its entity is in context, for example Create on the folder or root the create action runs on.
- An action that only opens a choice of operations gates with `oneOf` over the options' verbs; each option gates its own.

## Step 4: Gate entity-detail workspaces

In each workspace context that extends an entity-detail base, including folder workspaces, with the verbs the server requires for that workspace's create and update endpoints:

```typescript
import { UMB_{RESOURCE}_PERMISSION_CREATE, UMB_{RESOURCE}_PERMISSION_UPDATE } from '../permissions/constants.js';
import { UmbEntityDetailWorkspacePermissionBridgeController } from '@umbraco-cms/backoffice/workspace';

// in the constructor, after super()
new UmbEntityDetailWorkspacePermissionBridgeController(this, {
	create: UMB_{RESOURCE}_PERMISSION_CREATE,
	update: UMB_{RESOURCE}_PERMISSION_UPDATE,
});
```

Don't add read-only rules or forbidden states for these verbs yourself.

## Step 5: Check from code

Only where a manifest condition can't reach — UI inside an element or modal, or an action that stays visible but disabled.

```typescript
import { umbPermissionRegistry } from '@umbraco-cms/backoffice/permission';

// in the constructor: each call creates a check that lives until the host is destroyed, so never call it from a callback that runs repeatedly
this.observe(
	umbPermissionRegistry.permissionDecision(this, { allOf: [UMB_{RESOURCE}_PERMISSION_CREATE] }),
	({ permitted }) => (this._canCreate = permitted === true),
	null,
);
```

For a one-off decision inside a method, `await umbPermissionRegistry.getPermissionDecision(this, config)` (see [Consuming](../../../docs/permissions.md#consuming) for when it settles). Pass the host where the verb applies, so evaluators read its entity context.

## Step 6: Test

Test this feature's wiring, not the permission system itself: the registry, the condition and the bridge have their own tests.

- Push permissions from a test source, `umbPermissionRegistry.setSource('Test.{Feature}', [...])`, and remove it in `afterEach`. The registry has no reset.
- **Workspace:** for each verb passed to the bridge, show that denying it changes the workspace (read-only for update, forbidden for create).
- **Code checks:** the permitted and the denied outcome.
- **Existing workspace tests:** once a workspace context creates the bridge, its tests must allow the verbs, or the workspace goes read-only or forbidden. `src/packages/webhook/webhook/workspace/webhook-workspace.context.test.ts` pushes a test source for this.
- **Manifest conditions:** no test per manifest. If the verbs are allowed by a `globalPermission` manifest, add the package to `src/environment-permission-gates.test.ts`, which fails when a verb gated in those manifests has no `globalPermission` allow.

## Checklist

- [ ] The approach matches what decides the verb (asked the user when unclear)
- [ ] Verbs that guard a server operation match the server's strings exactly
- [ ] Verbs are allowed by their owner (`globalPermission` manifest, user permission, or a source), in the same change as the gates
- [ ] Every manifest that performs the operation carries `Umb.Condition.Permission` with every verb it needs
- [ ] No new condition written for permission verbs, and no deprecated permission condition added
- [ ] Entity-detail workspaces use `UmbEntityDetailWorkspacePermissionBridgeController`
- [ ] Code checks enable on `permitted === true`, react to a denial on `permitted === false`, and call `permissionDecision()` once per host
- [ ] Verbs that guard a server operation are enforced by the server too
- [ ] Tests added; `npm run compile` and the affected tests pass
