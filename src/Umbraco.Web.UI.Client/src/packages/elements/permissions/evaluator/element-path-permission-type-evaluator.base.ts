import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UMB_ANCESTORS_ENTITY_CONTEXT, UMB_ENTITY_CONTEXT } from '@umbraco-cms/backoffice/entity';
import {
	mergeObservables,
	observeMultiple,
	UmbArrayState,
	UmbObjectState,
} from '@umbraco-cms/backoffice/observable-api';
import type {
	UmbPermission,
	UmbPermissionDenyReason,
	UmbPermissionTypeEvaluatorApi,
	UmbPermissionTypeEvaluatorResult,
} from '@umbraco-cms/backoffice/permission';

interface UmbElementPathPermissionEntity {
	entityType: string;
	unique: string | null;
}

/**
 * Grants and denies the verbs of one permission type for the entity in context, from the path of the entity and its
 * ancestors. It denies every verb it doesn't grant, so an allow from elsewhere, such as the current user's default
 * permissions, can't permit what the entity's permissions withhold.
 *
 * - Grants come from the nearest permission on the path (the entity and its ancestors) that has an `allow` list, even
 *   an empty one; without one, from the permissions that aren't bound to an entity (the defaults).
 * - A deny bound to the entity or an ancestor, or not bound to an entity, denies the verb.
 * - Without an entity in context it denies every verb. It answers `undefined` until it knows the entity and its
 *   ancestors.
 */
export abstract class UmbElementPathPermissionTypeEvaluatorBase<MetaType>
	extends UmbControllerBase
	implements UmbPermissionTypeEvaluatorApi<MetaType>
{
	#permissions = new UmbArrayState<UmbPermission<MetaType>>([], (x) => x);
	/** `undefined` while unknown, `null` without an entity context. */
	#entity = new UmbObjectState<UmbElementPathPermissionEntity | null | undefined>(undefined);
	/** `undefined` until the ancestors are known; empty without an ancestors context. */
	#ancestorUniques = new UmbObjectState<Array<string> | undefined>(undefined);
	#destroyed = false;

	constructor(host: UmbControllerHost) {
		super(host);

		this.consumeContext(UMB_ENTITY_CONTEXT, (context) => {
			if (!context) {
				this.removeUmbControllerByAlias('_observeEntity');
				this.#entity.setValue(null);
				return;
			}
			this.observe(
				observeMultiple([context.entityType, context.unique]),
				([entityType, unique]) =>
					this.#entity.setValue(entityType && unique !== undefined ? { entityType, unique } : undefined),
				'_observeEntity',
			);
		})
			// Rejects when no provider answers, which consumeContext's callback never reports; then deny every verb.
			.asPromise()
			.catch(() => {
				if (this.#destroyed) return;
				this.#entity.setValue(null);
			});

		this.consumeContext(UMB_ANCESTORS_ENTITY_CONTEXT, (context) => {
			if (!context) {
				this.removeUmbControllerByAlias('_observeAncestors');
				this.#ancestorUniques.setValue([]);
				return;
			}
			this.observe(
				context.ancestors,
				(ancestors) =>
					this.#ancestorUniques.setValue(
						(ancestors ?? []).map((ancestor) => ancestor.unique).filter((unique) => unique !== null),
					),
				'_observeAncestors',
			);
		})
			// Rejects when no provider answers; the entity then has no known ancestors.
			.asPromise()
			.catch(() => {
				if (this.#destroyed) return;
				this.#ancestorUniques.setValue([]);
			});
	}

	/**
	 * Gets the unique of the entity a permission is bound to.
	 * @param {MetaType | undefined} meta - The permission's meta.
	 * @returns {string | undefined} The unique, or `undefined` for a permission that isn't bound to an entity.
	 */
	protected abstract getBoundUnique(meta: MetaType | undefined): string | undefined;

	setPermissions(permissions: Array<UmbPermission<MetaType>>) {
		this.#permissions.setValue(permissions);
	}

	results(verbs: Array<string>) {
		return mergeObservables(
			[this.#permissions.asObservable(), this.#entity.asObservable(), this.#ancestorUniques.asObservable()],
			([permissions, entity, ancestorUniques]) => this.#getResults(verbs, permissions, entity, ancestorUniques),
		);
	}

	/**
	 * Grants or denies each verb for the entity in context.
	 * @param {Array<string>} verbs - The verbs to give results for.
	 * @param {Array<UmbPermission<MetaType>>} permissions - The permissions of this type.
	 * @param {UmbElementPathPermissionEntity | null | undefined} entity - `null` without an entity context, `undefined` while unknown.
	 * @param {Array<string> | undefined} ancestorUniques - The uniques of the entity's ancestors, `undefined` while unknown.
	 * @returns {Record<string, UmbPermissionTypeEvaluatorResult> | undefined} The results, `undefined` while unknown.
	 */
	#getResults(
		verbs: Array<string>,
		permissions: Array<UmbPermission<MetaType>>,
		entity: UmbElementPathPermissionEntity | null | undefined,
		ancestorUniques: Array<string> | undefined,
	): Record<string, UmbPermissionTypeEvaluatorResult> | undefined {
		if (entity === undefined) return undefined;
		if (entity === null) {
			return Object.fromEntries(verbs.map((verb) => [verb, { permitted: false }]));
		}
		if (ancestorUniques === undefined) return undefined;

		const path = entity.unique === null ? [...ancestorUniques] : [...ancestorUniques, entity.unique];
		const allowed = this.#getAllowedVerbs(permissions, path);

		const results: Record<string, UmbPermissionTypeEvaluatorResult> = {};
		for (const verb of verbs) {
			const denying = permissions.filter((permission) => {
				if (!permission.deny?.includes(verb)) return false;
				const bound = this.getBoundUnique(permission.meta);
				return bound === undefined || path.includes(bound);
			});
			if (denying.length > 0) {
				const denyReasons = denying
					.map((permission) => permission.denyReason)
					.filter((reason): reason is UmbPermissionDenyReason => reason !== undefined);
				results[verb] = { permitted: false, denyReasons };
			} else {
				results[verb] = { permitted: allowed.has(verb) };
			}
		}
		return results;
	}

	/**
	 * Gets the allowed verbs: from the nearest permissions on the path that have an `allow` list, otherwise the defaults.
	 * @param {Array<UmbPermission<MetaType>>} permissions - The permissions of this type.
	 * @param {Array<string>} path - The uniques of the entity's ancestors and the entity, root first.
	 * @returns {Set<string>} The allowed verbs.
	 */
	#getAllowedVerbs(permissions: Array<UmbPermission<MetaType>>, path: Array<string>): Set<string> {
		const allowing = permissions.filter((permission) => permission.allow !== undefined);
		for (const unique of [...path].reverse()) {
			const nearest = allowing.filter((permission) => this.getBoundUnique(permission.meta) === unique);
			if (nearest.length > 0) return new Set(nearest.flatMap((permission) => permission.allow ?? []));
		}
		return new Set(
			allowing
				.filter((permission) => this.getBoundUnique(permission.meta) === undefined)
				.flatMap((permission) => permission.allow ?? []),
		);
	}

	override destroy() {
		this.#destroyed = true;
		super.destroy();
		this.#permissions.destroy();
		this.#entity.destroy();
		this.#ancestorUniques.destroy();
	}
}
