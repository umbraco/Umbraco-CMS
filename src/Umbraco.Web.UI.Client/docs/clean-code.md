# Clean Code
[← Umbraco Backoffice](../CLAUDE.md) | [← Monorepo Root](../../../CLAUDE.md)

Code-quality rules specific to backoffice code: size targets, dependency injection, comments, feature parity with core and the type-safety choices. For adding and removing DOM listeners, see [Event Listener Cleanup](./event-listener-cleanup.md).

---

## Size Targets

- **Functions**: aim for ≤30 lines; 50 is the maximum, enforced in code review.
- **Classes**: aim for <300 lines; extract logic into controllers or utilities beyond that.

## Dependency Injection

**Context API** (Preferred):

```typescript
export class UmbMyElement extends UmbElementMixin(LitElement) {
	#authContext?: UmbAuthContext;

	constructor() {
		super();

		// Consume context (dependency injection)
		this.consumeContext(UMB_AUTH_CONTEXT, (context) => {
			this.#authContext = context;
		});
	}
}
```

**Controller Pattern**:

```typescript
export class UmbMyController extends UmbControllerBase {
	#repository: UmbContentRepository;

	constructor(host: UmbControllerHost, repository: UmbContentRepository) {
		super(host);
		this.#repository = repository;
	}
}

// Usage
#controller = new UmbMyController(this, new UmbContentRepository());
```

## Comments and Documentation

The rules — default to no comment, when a comment is justified, no provenance comments, TODOs — are the repository-wide [Code Comment Policy](../../../CLAUDE.md#code-comment-policy), with [General-Purpose by Default](../../../CLAUDE.md#general-purpose-by-default) as the design principle behind them. This section covers only what is specific to TypeScript / Lit code.

**Worked example**: a line calling `resetState()` does not need `// Reset state` above it. A method named `validateInput` does not need `// Validate input` above it. Nor does a comment narrating a sequence of calls — the order is already in the code. A typical justified comment in the backoffice is a workaround for a specific bug or browser quirk: anchor it to an issue (`(#21996)`) so it can be deleted when the upstream fix lands.

**JSDoc for Web Components** (still required — this is the public contract, and web-component-analyzer reads it):

```typescript
/**
 * A button component that triggers document actions.
 * @element umb-document-action-button
 * @fires {CustomEvent} action-click - Fired when action is clicked
 * @slot - Default slot for button content
 * @cssprop --umb-button-color - Button text color
 */
export class UmbDocumentActionButton extends LitElement {
	/**
	 * The action identifier
	 * @attr
	 * @type {string}
	 */
	@property({ type: String })
	action = '';
}
```

**TODOs**:

```typescript
// TODO: Implement pagination [NL]
// TODO: Memory leak in subscription [JOV]
// TODO: Temporary workaround for API bug [LK]
```

## Feature Parity with Core Equivalents

When implementing a new component that mirrors an existing core or sibling implementation (e.g. a new collection action alongside document/media/member equivalents), do a side-by-side comparison against the core version before considering it done.

**Checklist**:

1. **Full API surface**: Read the reference implementation's controller/API usage line by line. Every method call, callback, and property access on controllers in the reference must have a counterpart in the new implementation — don't cherry-pick only the obvious ones.
2. **Error handling**: Match the core's error handling pattern (e.g. `.catch(() => {})` on `execute()` calls) to prevent unhandled promise rejections.
3. **Type hierarchy**: Before defining new interfaces, search for existing base types (e.g. `UmbNamedEntityModel` vs `UmbEntityModel`) that already declare the fields you need. Use the most specific base.
4. **UI consistency**: Check CSS from sibling implementations (e.g. `max-height` on scroll containers, icon fallbacks like `?? 'icon-document'`).
5. **Context-appropriate strings**: Don't reuse localization keys from another domain (e.g. `create_noDocumentTypes` in an elements context). Either create a new key or use only the inline fallback text.

**Core components to compare against** (common patterns):
- Collection create actions: `src/packages/core/collection/action/create/collection-create-action.element.ts`
- Entity create option modals: `src/packages/core/entity-action/common/create/modal/entity-create-option-action-list-modal.element.ts`
- Document/media/member equivalents in their respective `src/packages/` directories

## Patterns to Avoid

- `any` — use `unknown` or a proper type (lint only warns).
- Non-null assertions `!` unless absolutely necessary (lint does not catch these).
- `@ts-ignore` to silence TypeScript errors.
