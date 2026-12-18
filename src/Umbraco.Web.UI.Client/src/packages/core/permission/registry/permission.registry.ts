import type { UmbPermission, UmbPermissionConfig, UmbPermissionDecision } from '../types.js';
import { UmbPermissionCheckController } from './permission-check.controller.js';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { Observable } from '@umbraco-cms/backoffice/external/rxjs';
import { UmbArrayState } from '@umbraco-cms/backoffice/observable-api';

interface UmbPermissionSource {
	key: string;
	/** `undefined` while the source doesn't know its permissions yet. */
	permissions: Array<UmbPermission> | undefined;
}

/**
 * Collects permissions from sources and decides whether permission verbs are permitted. Denies by default.
 */
export class UmbPermissionRegistry {
	#sources = new UmbArrayState<UmbPermissionSource>([], (source) => source.key);
	/** Shared by every check, so a change is filtered and compared once per type instead of once per check. */
	#permissionsByType = new Map<string, Observable<Array<UmbPermission> | undefined>>();

	/**
	 * Sets the permissions of a source, replacing everything it set before. Pass `undefined` while the source doesn't
	 * know its permissions yet: checks then wait for it. A source whose
	 * permissions load asynchronously should do this as soon as it exists. To take a source out, use `removeSource()`.
	 * @param {string} key - Identifies the source, named like an alias.
	 * @param {Array<UmbPermission> | undefined} permissions - The permissions of the source, or `undefined` while it
	 * doesn't know them yet.
	 */
	setSource(key: string, permissions: Array<UmbPermission> | undefined): void {
		if (permissions === undefined) {
			this.#sources.appendOne({ key, permissions: undefined });
			return;
		}

		const validPermissions = permissions.filter((permission) => {
			if (typeof permission?.type === 'string' && permission.type !== '') return true;
			console.warn(`Permission from source "${key}" is ignored because it has no type.`, permission);
			return false;
		});
		this.#sources.appendOne({ key, permissions: validPermissions });
	}

	/**
	 * Removes a source and its permissions. Checks no longer wait for it if it was pending.
	 * @param {string} key - Identifies the source.
	 */
	removeSource(key: string): void {
		this.#sources.removeOne(key);
	}

	/**
	 * The permissions of one type from every source. To find out whether a verb is permitted, use `permissionDecision()`:
	 * it also applies the evaluators.
	 * @param {string} type - The permission type.
	 * @returns {Observable<Array<UmbPermission> | undefined>} The permissions, `undefined` while a source is pending.
	 */
	permissionsOfType(type: string): Observable<Array<UmbPermission> | undefined> {
		let permissions = this.#permissionsByType.get(type);
		if (!permissions) {
			permissions = this.#sources.asObservablePart((sources) => {
				if (sources.some((source) => source.permissions === undefined)) return undefined;
				return Object.freeze(
					sources.flatMap((source) => source.permissions ?? []).filter((permission) => permission.type === type),
				) as Array<UmbPermission>;
			});
			this.#permissionsByType.set(type, permissions);
		}
		return permissions;
	}

	/**
	 * The decision for the verbs in the config. Creates a check on the host that lives until the host is destroyed; each
	 * call creates its own.
	 * @param {UmbControllerHost} host - Where the verbs are checked.
	 * @param {UmbPermissionConfig} config - The verbs to check.
	 * @returns {Observable<UmbPermissionDecision>} The decision. Updates whenever the permissions or the evaluator results
	 * change.
	 */
	permissionDecision(host: UmbControllerHost, config: UmbPermissionConfig): Observable<UmbPermissionDecision> {
		return new UmbPermissionCheckController(host, this, config).decision;
	}

	/**
	 * The first decision for the verbs in the config where `permitted` isn't `undefined`. The check it creates on the host
	 * is destroyed once it has answered. The promise doesn't settle while a source is pending, while an evaluator involved
	 * hasn't answered unless a denied verb decides, or after the host is destroyed.
	 * @param {UmbControllerHost} host - Where the verbs are checked.
	 * @param {UmbPermissionConfig} config - The verbs to check.
	 * @returns {Promise<UmbPermissionDecision>} The decision.
	 */
	async getPermissionDecision(host: UmbControllerHost, config: UmbPermissionConfig): Promise<UmbPermissionDecision> {
		const check = new UmbPermissionCheckController(host, this, config);
		const decision = await check.getDecision();
		check.destroy();
		return decision;
	}
}

export const umbPermissionRegistry = new UmbPermissionRegistry();
