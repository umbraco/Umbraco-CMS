---
name: general-add-user-permission
description: Add user permissions that admins assign to user groups — verbs registered with `entityUserPermission` for an entity type, and, when admins assign them per entity, the granular user group UI and the permission type that applies them. Use when the user says "add a user permission for X", "let admins grant Y in user groups", "add granular permissions for X", "per-node / per-item permissions for X", or adds an entity type whose permissions the server stores per user group.
allowed-tools: Read, Write, Edit, Grep, Glob, Bash
---

# Add User Permission

Register verbs that admins assign to user groups. Gating UI with them is the `general-add-permission` skill, which this skill hands over to at the end.

## Read before proceeding

- **[Permissions — Choosing an approach](../../../docs/permissions.md#choosing-an-approach)**

## What you need from the user

1. **Package path** and the **entity type** the verbs belong to
2. **Verbs** — as in the `general-add-permission` skill, What you need, item 2.
3. **Per entity?** — whether admins assign the verbs only as the group's defaults, or also per entity. Per entity on an entity type without a permission type of its own needs [references/per-entity.md](references/per-entity.md) after Step 2. The entity type has one when a `permissionTypeEvaluator` already applies its per-entity permissions: then skip `per-entity.md`, as the owner source picks the new verb up from its `entityUserPermission`.

## Step 1: Declare the verbs

As in the `general-add-permission` skill, Step 1.

## Step 2: Register them

One `entityUserPermission` per verb. It shows the verb in the user group workspace, in the box for its entity type, and decides which verbs count as that entity type's. `examples/user-permission` is a complete example of verbs the group assigns as defaults, except that its labels are plain strings:

```typescript
// {package-path}/user-permissions/manifests.ts
import { UMB_{RESOURCE}_PERMISSION_UPDATE } from '../permissions/constants.js';
import { UMB_{RESOURCE}_ENTITY_TYPE } from '../entity.js';
import type { ManifestEntityUserPermission } from '@umbraco-cms/backoffice/user-permission';

export const manifests: Array<ManifestEntityUserPermission> = [
	{
		type: 'entityUserPermission',
		alias: 'Umb.EntityUserPermission.{Resource}.Update',
		name: 'Update {Resource} User Permission',
		forEntityTypes: [UMB_{RESOURCE}_ENTITY_TYPE],
		meta: {
			verbs: [UMB_{RESOURCE}_PERMISSION_UPDATE],
			label: '#{area}_{key}',
			description: '#{area}_{key}Description',
		},
	},
];
```

- Labels and descriptions are localization keys (the `general-add-localization` skill). A new entity type also needs `user_permissionsEntityGroup_{entityType}`, the heading of its box.
- `meta.group` sorts the verb into a group within the box, for example `'administration'`. A new group needs `actionCategories_{group}`, its heading.

## Step 3: Gate the UI

Continue with the `general-add-permission` skill, Steps 3–6. No `globalPermission` manifest: the user group allows the verbs.

## Checklist

- [ ] Verbs that guard a server operation match the server's strings exactly
- [ ] One `entityUserPermission` per verb, for the right entity type, with localized label and description
- [ ] Per-entity verbs on a new entity type follow [references/per-entity.md](references/per-entity.md)
- [ ] UI gated with the `general-add-permission` skill
- [ ] `npm run compile` and the affected tests pass
