# Per-entity user permissions

Read when admins assign the verbs per entity, on an entity type without a permission type of its own. The concepts are in [Types assigned per entity](../../../../docs/permissions.md#types-assigned-per-entity); this file is the procedure. `src/packages/documents/documents/` is the reference: `user-permissions/document/` for the user group side, `permissions/` for the registry side.

## Prerequisite: the server model

The server stores the per-entity permissions as an `IPermissionPresentationModel` subtype, and the client tells them apart by its `$type` string, such as `'DocumentPermissionPresentationModel'`. Search `src/packages/core/backend-api/types.gen.ts` for that string; the generated type names differ between versions. The granular user group UI (Step 1) needs the server to store and return the entries: without the model, skip Step 1 and tell the user. The permission type (Step 2) can be built first; until the server returns per-entity entries, only the defaults reach it.

## Step 1: The granular user group UI

```typescript
// {package-path}/user-permissions/manifests.ts
{
	type: 'userGranularPermission',
	alias: 'Umb.UserGranularPermission.{Resource}',
	name: '{Resource} Granular User Permission',
	forEntityTypes: [UMB_{RESOURCE}_ENTITY_TYPE],
	element: () => import('./input-{resource}-granular-user-permission.element.js'),
	meta: {
		schemaType: '{Resource}PermissionPresentationModel',
		label: '#{area}_{key}',
		description: '{#{area}_{key}Description}',
	},
}
```

The element edits the user group's entries of `schemaType`. Model it on `input-document-granular-user-permission.element.ts`:

- It receives `permissions` (the group's entries of `schemaType`) and `fallbackPermissions` (the group's defaults).
- It adds an entry by picking an entity and then its verbs in `UMB_ENTITY_USER_PERMISSION_MODAL`, preset with the defaults for the entity type.
- After any change it replaces `permissions` and dispatches `UmbChangeEvent`. The workspace then swaps every entry of `schemaType` for the new list, so the element always holds the whole list.

## Step 2: The permission type

```
{package-path}/permissions/
├── constants.ts        # UMB_{RESOURCE}_PERMISSION_TYPE and the verbs
├── types.ts            # Umb{Resource}PermissionMeta: { {resource}: { unique: string } }
├── manifests.ts        # permissionTypeEvaluator manifest
├── current-user/
│   └── current-user-{resource}-permission-source.controller.ts
└── evaluator/
    └── {resource}-permission-type-evaluator.ts
```

- **Owner source**: model it on `current-user-document-permission-source.controller.ts`. It reads the verbs from the `entityUserPermission` manifests for the entity type, matches `user.permissions` entries by `$type` with a type guard (declare the entry's shape locally when the generated type doesn't exist yet), and pushes the defaults plus one permission per entity. It sets `[]` until the user is known; the user's default source already keeps checks pending until then.
- **Evaluator**: read [permission-type-evaluator.md](../../general-create-permission-source/references/permission-type-evaluator.md) for the manifest and result rules, and apply the path, start node and host rules from [Types assigned per entity](../../../../docs/permissions.md#types-assigned-per-entity). `document-permission-type-evaluator.ts` implements them.
- **Hosts**: check every host that gates the verbs against the Hosts rule in [Types assigned per entity](../../../../docs/permissions.md#types-assigned-per-entity), and add the ancestors context where it is missing.
- **Entry point**: create the owner source in the package's `backofficeEntryPoint` and destroy it in `onUnload`, as in the `general-create-permission-source` skill, Step 2.

## Step 3: Test

- **Evaluator**, directly on a host that provides the entity and ancestor contexts: the nearest allow on the path wins over the defaults, an empty `allow` grants nothing, a deny on an ancestor blocks, nothing is granted outside the start nodes (if the entity type has them), every verb is denied without an entity context, and `undefined` while the entity is unknown.
- **Registry**, end to end with the owner source, the user's default source and the evaluator registered, as `documents/documents/permissions/document-permission.test.ts` does: the defaults permit a verb, an entity's own permission withholds it, and a package deny on an ancestor blocks it. Only this test shows that the defaults' `'global'` allow can't permit what an entity's own permission withholds.
- **Owner source**: the permissions it pushes for a user with defaults only and with per-entity entries, and that verbs not registered for the entity type are left out.
- **Workspace tests** that cover per-entity behaviour register the evaluator manifest, the verbs and the owner source; other workspace tests only need the verbs allowed, as in the `general-add-permission` skill, Step 6.

## Checklist

- [ ] The server's presentation model and its `$type` exist, or the user knows the granular UI waits for it
- [ ] `userGranularPermission` manifest with `schemaType` set to that `$type`, and its element
- [ ] Permission type, meta and evaluator per entity type with per-entity permissions
- [ ] The evaluator denies without an entity context, and applies start nodes where the entity type has them
- [ ] Every host that gates the verbs provides the entity and its ancestors
- [ ] Owner source filters verbs by `entityUserPermission`, never by prefix
- [ ] Owner source created by the entry point and destroyed in `onUnload`
- [ ] Tests added; `npm run compile` and the affected tests pass
