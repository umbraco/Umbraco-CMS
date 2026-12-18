# Permission type evaluator

Read when the permissions need a type of their own. The source from the skill pushes permissions of this type; the evaluator decides where they apply. `src/packages/documents/documents/permissions/` is the reference: constants, `types.ts`, the evaluator manifest, and `evaluator/document-permission-type-evaluator.ts`.

## Files

```
{package-path}/permissions/
├── constants.ts        # MY_{NAME}_PERMISSION_TYPE
├── types.ts            # UmbMy{Name}PermissionMeta
├── manifests.ts        # permissionTypeEvaluator manifest
└── evaluator/
    └── {name}-permission-type-evaluator.ts
```

## Type and meta

```typescript
// constants.ts
/** The permission type for {what}. A permission with `meta.{key}` applies to {scope}. */
export const MY_{NAME}_PERMISSION_TYPE = 'my-{name}';

// types.ts
export interface UmbMy{Name}PermissionMeta {
	{scope}: { unique: string };
}
```

Name the type for what its `meta` scopes; for a type assigned per entity, that is the entity type. Put type-defined fields in `meta`, never beside `allow`/`deny`. Export both from the package's public `constants.ts` and `types.ts` when other packages push this type.

## Manifest

```typescript
export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'permissionTypeEvaluator',
		alias: 'My.PermissionTypeEvaluator.{Name}',
		name: '{Name} Permission Type Evaluator',
		forPermissionType: MY_{NAME}_PERMISSION_TYPE,
		api: () => import('./evaluator/{name}-permission-type-evaluator.js'),
	},
];
```

## Evaluator

```typescript
import type { UmbMy{Name}PermissionMeta } from '../types.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { mergeObservables, UmbArrayState, UmbObjectState } from '@umbraco-cms/backoffice/observable-api';
import type {
	UmbPermission,
	UmbPermissionTypeEvaluatorApi,
	UmbPermissionTypeEvaluatorResult,
} from '@umbraco-cms/backoffice/permission';

type UmbMy{Name}Permission = UmbPermission<UmbMy{Name}PermissionMeta>;

export class UmbMy{Name}PermissionTypeEvaluator
	extends UmbControllerBase
	implements UmbPermissionTypeEvaluatorApi<UmbMy{Name}PermissionMeta>
{
	// Value-aware states: results are recomputed only when a value actually changes.
	#permissions = new UmbArrayState<UmbMy{Name}Permission>([], (x) => x);
	/** `undefined` while unknown, `null` where there is no scope of this type. */
	#scope = new UmbObjectState<string | null | undefined>(undefined);
	#destroyed = false;

	constructor(host: UmbControllerHost) {
		super(host);
		this.consumeContext(MY_SCOPE_CONTEXT, (context) => {
			// Observe what decides where the permissions apply and set #scope from it; null when context is undefined.
		})
			// The callback never runs when no provider answers, and a scope left undefined keeps every check undecided.
			.asPromise()
			.catch(() => {
				if (this.#destroyed) return;
				this.#scope.setValue(null);
			});
	}

	setPermissions(permissions: Array<UmbMy{Name}Permission>) {
		this.#permissions.setValue(permissions);
	}

	results(verbs: Array<string>) {
		return mergeObservables([this.#permissions.asObservable(), this.#scope.asObservable()], ([permissions, scope]) =>
			this.#getResults(verbs, permissions, scope),
		);
	}

	#getResults(
		verbs: Array<string>,
		permissions: Array<UmbMy{Name}Permission>,
		scope: string | null | undefined,
	): Record<string, UmbPermissionTypeEvaluatorResult> | undefined {
		if (scope === undefined) return undefined;
		// Without a scope: {} for a type that restricts, or deny every verb for a type that grants (see Result rules).
		if (scope === null) return {};
		// Return a result only for the verbs this type decides here.
	}

	override destroy() {
		this.#destroyed = true;
		super.destroy();
		this.#permissions.destroy();
		this.#scope.destroy();
	}
}

export { UmbMy{Name}PermissionTypeEvaluator as api };
```

## Result rules

- Return `undefined` until you know the answer, including whether the host has a scope of your type at all. Resolve an absent context to "no scope", or every check involving your verbs stays undecided.
- Where the host has no scope of your type, the answer depends on whether your type grants:
  - A type that grants (its owner source pushes allows) denies every requested verb, so a `'global'` allow can't permit its verbs where it can't decide. For a type assigned per entity, see [Types assigned per entity](../../../../docs/permissions.md#types-assigned-per-entity).
  - A type that only restricts gives no result (`{}`). A result there leaks: `permitted: false` denies the verb where your rule doesn't apply, `permitted: true` grants it.
- A type that only restricts never answers `permitted: true`, not even where its rule passes: a `true` permits the verb without a `'global'` allow, so it would grant the verb to users nothing else allows it to.
- Leave out verbs you neither grant nor deny, but where your permissions restrict, answer `permitted: false` for the verbs you withhold: a verb you leave out is decided by a `'global'` allow ([How the registry decides](../../../../docs/permissions.md#how-the-registry-decides)).
- `results(verbs)` receives every verb of the check, other types' included, but only results for verbs your type's permissions mention are counted. A verb your permissions don't mention can't be denied by your evaluator, so a source that restricts must put the verb in `deny` or `allow`.
- Decide where you apply from contexts on the host (`UMB_ENTITY_CONTEXT`, `UMB_ANCESTORS_ENTITY_CONTEXT`, `UMB_ENTITY_CONTENT_TYPE_ENTITY_CONTEXT`, …), and every host that gates the verb must provide them ([Scope](../../../../docs/permissions.md#scope)). Where one is missing, a granting type denies the verb there and a restricting type's rule silently doesn't apply.
- The registry creates an evaluator for every check whose verbs your type's permissions mention, on every host that checks them, so read from contexts or a shared, cached store; never request data per evaluator instance.
- Carry `denyReason` from the denying permissions into `denyReasons`.

## Tests

Test the evaluator directly, with `setPermissions()` and `results()` on a host that provides the contexts it reads, not through the registry:

- For each rule, the result where it grants and where it denies
- `undefined` while the scope is unknown, and the result where the host has no scope, including when no provider answers
