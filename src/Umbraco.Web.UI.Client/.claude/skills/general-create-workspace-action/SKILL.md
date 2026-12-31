---
name: general-create-workspace-action
description: Add a button to a workspace's footer toolbar (a `workspaceAction`) or an item in an action's dropdown (a `workspaceActionMenuItem`). Use when the user says "add a save/publish/X button to the workspace", "add an option under the Save and publish dropdown", or when a workspace needs a new user-triggered operation — including actions that open a confirmation or picker modal first.
allowed-tools: Read, Write, Edit, Grep, Glob
---

# Create Workspace Action

## Foundational documentation

- **[Workspaces — Save/Submit Flow](../../../docs/workspaces.md#savesubmit-flow)** — Built-in action classes and what `requestSubmit()` does
- **[Workspaces — Workspace Conditions](../../../docs/workspaces.md#workspace-conditions)** — Conditions for scoping an action
- **[Manifests — forWorkspaceActions](../../../docs/manifests.md#forworkspaceactions--linking-menu-items-to-actions)** — Linking menu items to an action

## What you need from the user

1. **Target workspace alias** (e.g., `UMB_WEBHOOK_WORKSPACE_ALIAS`)
2. **Button or dropdown item** — a `workspaceAction`, or a `workspaceActionMenuItem` under an existing action alias
3. **What it does** — call into a workspace context, open a modal, navigate (`getHref()`)
4. **Does it open a modal before doing the real work?** If yes, read [references/modal-gated-action.md](references/modal-gated-action.md) before writing the class.

## Step 1: Decide whether you need a class

Plain save or submit needs no class. Use the built-in one in the manifest: `api: UmbSubmitWorkspaceAction` (most entities) or `UmbSaveWorkspaceAction`. Skip to Step 3.

## Step 2: Create the action class

Keep the logic in a workspace context; the action only finds the context and calls it. If no context owns the operation yet, add one with the `general-create-workspace-context` skill.

File: `{feature}.action.ts`. A dropdown item extends `UmbWorkspaceActionMenuItemBase` instead of `UmbWorkspaceActionBase`.

```typescript
import { UMB_{ENTITY}_{FEATURE}_WORKSPACE_CONTEXT } from '../workspace-context/constants.js';
import { UmbWorkspaceActionBase } from '@umbraco-cms/backoffice/workspace';

export class Umb{Entity}{Feature}WorkspaceAction extends UmbWorkspaceActionBase {
	override async execute() {
		const context = await this.getContext(UMB_{ENTITY}_{FEATURE}_WORKSPACE_CONTEXT);
		if (!context) throw new Error('{Feature} workspace context not found');
		return context.{operation}();
	}
}

export { Umb{Entity}{Feature}WorkspaceAction as api };
```

A rejected `execute()` shows the failed state on the button; a resolved one shows success.

## Step 3: Manifest

Labels are localization keys (`#area_key`); add new keys with the `general-add-localization` skill.

```typescript
import { UMB_WORKSPACE_CONDITION_ALIAS } from '@umbraco-cms/backoffice/workspace';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'workspaceAction',
		kind: 'default',
		alias: 'Umb.WorkspaceAction.{Entity}.{Feature}',
		name: '{Feature} {Entity} Workspace Action',
		weight: 50,
		api: () => import('./{feature}.action.js'),
		meta: {
			label: '#{area}_{key}',
			// look: 'primary', color: 'positive' — only for the workspace's main action
		},
		conditions: [{ alias: UMB_WORKSPACE_CONDITION_ALIAS, match: UMB_{ENTITY}_WORKSPACE_ALIAS }],
	},
];
```

Dropdown item instead:

```typescript
{
	type: 'workspaceActionMenuItem',
	kind: 'default',
	alias: 'Umb.{Entity}.WorkspaceActionMenuItem.{Feature}',
	name: '{Feature}',
	api: () => import('./{feature}.action.js'),
	forWorkspaceActions: 'Umb.WorkspaceAction.{Entity}.{ParentAction}',
	meta: { label: '#{area}_{key}' },
	conditions: [ /* e.g. permission, entity-is-not-trashed */ ],
}
```

Higher `weight` sits further right. Add conditions such as `UMB_WORKSPACE_ENTITY_IS_NEW_CONDITION_ALIAS` or `Umb.Condition.Permission` (`general-add-permission` skill) to hide the action where it can't apply — see [Design Choices — Buttons](../../../docs/design-choices.md#buttons) for `look` and `color`.

## Step 4: Wire up

Spread the manifests into the module's `manifests.ts`.

## Reference implementations

- Built-in save: `src/packages/core/workspace/components/workspace-action/common/save/save.action.ts`
- Calls a feature context: `src/packages/documents/documents/publishing/unpublish/workspace-action/`
- Modal first: `src/packages/documents/documents/publishing/publish/workspace-action/save-and-publish.action.ts`

## Checklist

- [ ] Built-in action class used where it fits
- [ ] Logic lives in a workspace context, not the action
- [ ] Modal-gated actions follow [references/modal-gated-action.md](references/modal-gated-action.md)
- [ ] Class exported as `api`
- [ ] Label is a localization key
- [ ] Scoped with `UMB_WORKSPACE_CONDITION_ALIAS` (button) or `forWorkspaceActions` (dropdown item)
- [ ] Compiles: `npm run compile`
