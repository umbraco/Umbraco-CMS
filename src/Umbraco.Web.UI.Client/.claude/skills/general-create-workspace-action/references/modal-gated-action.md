# Modal-Gated Workspace Action

For actions in the `general-create-workspace-action` skill ([SKILL.md](../SKILL.md)) that open a confirmation or picker modal before doing the real work.

Without opting in, the button shows `waiting` on click — a spinner while the modal is open — and `success` the moment the user cancels. The deferred-feedback contract makes the button wait for the real work instead.

| Piece | Where | Role |
|---|---|---|
| `UmbWorkspaceActionExecutionOptions` | `@umbraco-cms/backoffice/workspace` | Type with `onActionStarting?: () => void` |
| `notifyWorkspaceActionStarting(options)` | `@umbraco-cms/backoffice/workspace` | Calls `options?.onActionStarting?.()` once, where real work begins |
| `UmbWorkspaceActionBase.setExecuting(value)` | `workspace-action-base.controller.ts` | Creates the `isExecuting` observable on first call; the button observes it |

## Action side

Opt in from the constructor, pass the callback to the context method, and reset in `finally`:

```typescript
export class Umb{Entity}{Feature}WorkspaceAction extends UmbWorkspaceActionBase {
	constructor(host: UmbControllerHost, args: UmbWorkspaceActionArgs<never>) {
		super(host, args);
		this.setExecuting(false);
	}

	override async execute() {
		try {
			const context = await this.getContext(UMB_{ENTITY}_{FEATURE}_WORKSPACE_CONTEXT);
			if (!context) throw new Error('{Feature} workspace context not found');
			await context.{operation}({ onActionStarting: () => this.setExecuting(true) });
		} finally {
			this.setExecuting(false);
		}
	}
}
```

## Context side

Accept the options and call `notifyWorkspaceActionStarting` after the modal resolves:

```typescript
public async {operation}(options?: UmbWorkspaceActionExecutionOptions): Promise<void> {
	const result = await umbOpenModal(this, MY_CONFIRM_MODAL, { /* ... */ }).catch(() => undefined);
	if (!result) return; // cancelled: button stays idle

	notifyWorkspaceActionStarting(options);
	await this.#repository.{operation}(result);
}
```

## What the button shows

| `isExecuting` | Button |
|---|---|
| Not created (action didn't opt in) | `waiting` on click, then `success` / `failed` |
| Created, never `true` | Idle — the cancel path |
| Flipped to `true` | `waiting`, then `success` on resolve, `failed` on reject |

Anything that rejects before `setExecuting(true)` — modal cancel, a missing context — leaves the button idle. The error still reaches the console.

## Overriding a method that takes the options

When a subclass overrides a context method that accepts `UmbWorkspaceActionExecutionOptions` (for example `_handleSave`), forward the argument. TypeScript doesn't flag a dropped parameter; the spinner just stops working.

```typescript
protected override async _handleSave(executionOptions?: UmbWorkspaceActionExecutionOptions) {
	// ...
	await super._handleSave(executionOptions);
}
```

## Reference implementations

- `UmbSaveWorkspaceAction` — `src/packages/core/workspace/components/workspace-action/common/save/save.action.ts`
- `UmbDocumentSaveAndPublishWorkspaceAction` — `src/packages/documents/documents/publishing/publish/workspace-action/save-and-publish.action.ts`
- Context side: `UmbContentDetailWorkspaceContextBase._handleSave` and `UmbDocumentPublishingWorkspaceContext.saveAndPublish`
