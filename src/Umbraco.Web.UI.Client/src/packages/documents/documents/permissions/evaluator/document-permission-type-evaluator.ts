import { UMB_DOCUMENT_ENTITY_TYPE, UMB_DOCUMENT_ROOT_ENTITY_TYPE } from '../../entity.js';
import { UMB_DOCUMENT_RECYCLE_BIN_ROOT_ENTITY_TYPE } from '../../recycle-bin/root/entity.js';
import type { UmbDocumentPermissionMeta } from '../types.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UMB_CURRENT_USER_CONTEXT } from '@umbraco-cms/backoffice/current-user';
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

type UmbDocumentPermission = UmbPermission<UmbDocumentPermissionMeta>;

interface UmbDocumentPermissionEntity {
	entityType: string;
	unique: string | null;
}

interface UmbDocumentPermissionStartNodes {
	hasRootAccess: boolean;
	uniques: Array<string>;
}

const DOCUMENT_ENTITY_TYPES = [
	UMB_DOCUMENT_ENTITY_TYPE,
	UMB_DOCUMENT_ROOT_ENTITY_TYPE,
	UMB_DOCUMENT_RECYCLE_BIN_ROOT_ENTITY_TYPE,
];

/**
 * Grants and denies document permission verbs for the document in context, from the permissions of the document
 * permission type. It denies every verb it doesn't grant, so an allow from elsewhere, such as the current user's
 * default permissions, can't permit what the document's permissions withhold.
 *
 * - Grants come from the nearest permission on the document's path (the document and its ancestors) that has an
 *   `allow` list, even an empty one; without one, from the permissions without `meta.document` (the defaults).
 * - A deny on the document or an ancestor, or without `meta.document`, denies the verb.
 * - Outside the current user's document start nodes it grants nothing. At the content and recycle bin roots the path
 *   is empty, so only root access passes and the defaults decide.
 * - Without a document entity in context it denies every verb. It answers `undefined` until it knows the entity,
 *   and in a document context until it knows the current user.
 */
export class UmbDocumentPermissionTypeEvaluator
	extends UmbControllerBase
	implements UmbPermissionTypeEvaluatorApi<UmbDocumentPermissionMeta>
{
	#permissions = new UmbArrayState<UmbDocumentPermission>([], (x) => x);
	/** `undefined` while unknown, `null` without an entity context. */
	#entity = new UmbObjectState<UmbDocumentPermissionEntity | null | undefined>(undefined);
	#ancestorUniques = new UmbArrayState<string>([], (x) => x);
	#startNodes = new UmbObjectState<UmbDocumentPermissionStartNodes | undefined>(undefined);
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
			this.observe(
				context?.ancestors,
				(ancestors) =>
					this.#ancestorUniques.setValue(
						(ancestors ?? []).map((ancestor) => ancestor.unique).filter((unique) => unique !== null),
					),
				'_observeAncestors',
			);
		});

		this.consumeContext(UMB_CURRENT_USER_CONTEXT, (context) => {
			this.observe(
				context ? observeMultiple([context.hasDocumentRootAccess, context.documentStartNodeUniques]) : undefined,
				(values) => {
					const [hasRootAccess, startNodes] = values ?? [];
					this.#startNodes.setValue(
						hasRootAccess === undefined || startNodes === undefined
							? undefined
							: { hasRootAccess, uniques: startNodes.map((startNode) => startNode.unique) },
					);
				},
				'_observeStartNodes',
			);
		});
	}

	setPermissions(permissions: Array<UmbDocumentPermission>) {
		this.#permissions.setValue(permissions);
	}

	results(verbs: Array<string>) {
		return mergeObservables(
			[
				this.#permissions.asObservable(),
				this.#entity.asObservable(),
				this.#ancestorUniques.asObservable(),
				this.#startNodes.asObservable(),
			],
			([permissions, entity, ancestorUniques, startNodes]) =>
				this.#getResults(verbs, permissions, entity, ancestorUniques, startNodes),
		);
	}

	/**
	 * Grants or denies each verb for the entity in context.
	 * @param {Array<string>} verbs - The verbs to give results for.
	 * @param {Array<UmbDocumentPermission>} permissions - The permissions of the document permission type.
	 * @param {UmbDocumentPermissionEntity | null | undefined} entity - `null` without an entity context, `undefined` while unknown.
	 * @param {Array<string>} ancestorUniques - The uniques of the entity's ancestors.
	 * @param {UmbDocumentPermissionStartNodes | undefined} startNodes - `undefined` while unknown.
	 * @returns {Record<string, UmbPermissionTypeEvaluatorResult> | undefined} The results, `undefined` while unknown.
	 */
	#getResults(
		verbs: Array<string>,
		permissions: Array<UmbDocumentPermission>,
		entity: UmbDocumentPermissionEntity | null | undefined,
		ancestorUniques: Array<string>,
		startNodes: UmbDocumentPermissionStartNodes | undefined,
	): Record<string, UmbPermissionTypeEvaluatorResult> | undefined {
		if (entity === undefined) return undefined;
		if (entity === null || !DOCUMENT_ENTITY_TYPES.includes(entity.entityType)) {
			return Object.fromEntries(verbs.map((verb) => [verb, { permitted: false }]));
		}
		if (startNodes === undefined) return undefined;

		const path =
			entity.entityType === UMB_DOCUMENT_ENTITY_TYPE && entity.unique !== null
				? [...ancestorUniques, entity.unique]
				: [];
		const isWithinStartNodes = startNodes.hasRootAccess || path.some((unique) => startNodes.uniques.includes(unique));
		const allowed = this.#getAllowedVerbs(permissions, path);

		const results: Record<string, UmbPermissionTypeEvaluatorResult> = {};
		for (const verb of verbs) {
			const denying = permissions.filter(
				(permission) =>
					permission.deny?.includes(verb) &&
					(permission.meta?.document === undefined || path.includes(permission.meta.document.unique)),
			);
			if (denying.length > 0) {
				const denyReasons = denying
					.map((permission) => permission.denyReason)
					.filter((reason): reason is UmbPermissionDenyReason => reason !== undefined);
				results[verb] = { permitted: false, denyReasons };
			} else {
				results[verb] = { permitted: isWithinStartNodes && allowed.has(verb) };
			}
		}
		return results;
	}

	/**
	 * Gets the allowed verbs: from the nearest permissions on the path that have an `allow` list, otherwise the defaults.
	 * @param {Array<UmbDocumentPermission>} permissions - The permissions of the document permission type.
	 * @param {Array<string>} path - The uniques of the document's ancestors and the document, root first.
	 * @returns {Set<string>} The allowed verbs.
	 */
	#getAllowedVerbs(permissions: Array<UmbDocumentPermission>, path: Array<string>): Set<string> {
		const allowing = permissions.filter((permission) => permission.allow !== undefined);
		for (const unique of [...path].reverse()) {
			const nearest = allowing.filter((permission) => permission.meta?.document.unique === unique);
			if (nearest.length > 0) return new Set(nearest.flatMap((permission) => permission.allow ?? []));
		}
		return new Set(
			allowing
				.filter((permission) => permission.meta?.document === undefined)
				.flatMap((permission) => permission.allow ?? []),
		);
	}

	override destroy() {
		this.#destroyed = true;
		super.destroy();
		this.#permissions.destroy();
		this.#entity.destroy();
		this.#ancestorUniques.destroy();
		this.#startNodes.destroy();
	}
}

export { UmbDocumentPermissionTypeEvaluator as api };
