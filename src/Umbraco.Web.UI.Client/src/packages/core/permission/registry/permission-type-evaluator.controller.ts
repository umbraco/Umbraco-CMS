import type { ManifestPermissionTypeEvaluator } from '../evaluator/permission-type-evaluator.extension.js';
import type { UmbPermissionTypeEvaluatorApi, UmbPermissionTypeEvaluatorResult } from '../evaluator/types.js';
import type { UmbPermission } from '../types.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { loadManifestApi, type ClassConstructor } from '@umbraco-cms/backoffice/extension-api';
import { UmbObjectState } from '@umbraco-cms/backoffice/observable-api';

type UmbPermissionTypeEvaluatorConstructor = ClassConstructor<UmbPermissionTypeEvaluatorApi>;

/**
 * Creates one permission type evaluator, passes it the permissions it is given, and holds its results.
 * An evaluator that can't be created denies the verbs.
 */
export class UmbPermissionTypeEvaluatorController extends UmbControllerBase {
	/** Once a manifest's class has loaded, every later evaluator of it is created without waiting. */
	static #apiConstructors = new WeakMap<ManifestPermissionTypeEvaluator, UmbPermissionTypeEvaluatorConstructor>();
	/** Shared while a manifest's class loads, so the evaluators that wait for it load it once. */
	static #apiConstructorLoads = new WeakMap<
		ManifestPermissionTypeEvaluator,
		Promise<UmbPermissionTypeEvaluatorConstructor | undefined>
	>();

	#verbs: Array<string>;
	#apiConstructor?: UmbPermissionTypeEvaluatorConstructor;
	#permissions?: Array<UmbPermission>;
	#api?: UmbPermissionTypeEvaluatorApi;

	#results = new UmbObjectState<Record<string, UmbPermissionTypeEvaluatorResult> | undefined>(undefined);
	/** `undefined` until the evaluator has answered. */
	readonly results = this.#results.asObservable();

	#destroyed = false;

	/**
	 * The evaluator is created once its class has loaded and its permissions are set, so it always has permissions
	 * before it is asked for results.
	 * @param {UmbControllerHost} host - Where the verbs are checked.
	 * @param {ManifestPermissionTypeEvaluator} manifest - The evaluator's manifest.
	 * @param {Array<string>} verbs - The verbs to ask the evaluator about.
	 */
	constructor(host: UmbControllerHost, manifest: ManifestPermissionTypeEvaluator, verbs: Array<string>) {
		super(host);
		this.#verbs = verbs;
		this.#apiConstructor = UmbPermissionTypeEvaluatorController.#apiConstructors.get(manifest);
		if (!this.#apiConstructor) {
			this.#load(manifest);
		}
	}

	/**
	 * Sets the permissions of the evaluator's type.
	 * @param {Array<UmbPermission>} permissions - The permissions.
	 */
	setPermissions(permissions: Array<UmbPermission>): void {
		this.#permissions = permissions;
		if (this.#api) {
			this.#api.setPermissions(permissions);
		} else {
			this.#createWhenReady();
		}
	}

	async #load(manifest: ManifestPermissionTypeEvaluator) {
		const apiConstructor = await UmbPermissionTypeEvaluatorController.#loadApiConstructor(manifest);
		if (this.#destroyed) return;

		if (!apiConstructor) {
			this.#results.setValue(Object.fromEntries(this.#verbs.map((verb) => [verb, { permitted: false }])));
			return;
		}

		this.#apiConstructor = apiConstructor;
		this.#createWhenReady();
	}

	#createWhenReady() {
		if (this.#api || !this.#apiConstructor || !this.#permissions) return;
		const api = new this.#apiConstructor(this);
		this.#api = api;
		api.setPermissions(this.#permissions);
		this.observe(api.results(this.#verbs), (results) => this.#results.setValue(results), null);
	}

	/**
	 * Loads the class of the manifest's evaluator. A load that fails is tried again by the next evaluator.
	 * @param {ManifestPermissionTypeEvaluator} manifest - The evaluator's manifest.
	 * @returns {Promise<UmbPermissionTypeEvaluatorConstructor | undefined>} The class, `undefined` if it can't be loaded.
	 */
	static #loadApiConstructor(
		manifest: ManifestPermissionTypeEvaluator,
	): Promise<UmbPermissionTypeEvaluatorConstructor | undefined> {
		let load = UmbPermissionTypeEvaluatorController.#apiConstructorLoads.get(manifest);
		if (load) return load;

		const apiProperty = manifest.api ?? manifest.js;
		load = (apiProperty ? loadManifestApi(apiProperty) : Promise.resolve(undefined))
			.then((apiConstructor) => {
				if (!apiConstructor) throw new Error('The manifest has no `api` or `js` with an `api` or `default` export.');
				UmbPermissionTypeEvaluatorController.#apiConstructors.set(manifest, apiConstructor);
				return apiConstructor;
			})
			.catch((error) => {
				console.error(`Permission type evaluator "${manifest.alias}" could not be created.`, error);
				return undefined;
			})
			.finally(() => UmbPermissionTypeEvaluatorController.#apiConstructorLoads.delete(manifest));
		UmbPermissionTypeEvaluatorController.#apiConstructorLoads.set(manifest, load);
		return load;
	}

	override destroy(): void {
		this.#destroyed = true;
		super.destroy();
		this.#api = undefined;
		this.#results.destroy();
	}
}
