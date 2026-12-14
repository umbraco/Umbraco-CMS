import { UMB_GLOBAL_PERMISSION_TYPE } from '../constants.js';
import type { ManifestPermissionTypeEvaluator } from '../evaluator/permission-type-evaluator.extension.js';
import type { UmbPermissionTypeEvaluatorVerdict } from '../evaluator/types.js';
import type { UmbPermission, UmbPermissionConfig, UmbPermissionDenyReason, UmbPermissionResult } from '../types.js';
import type { UmbPermissionRegistry } from './permission.registry.js';
import { UmbPermissionTypeEvaluatorController } from './permission-type-evaluator.controller.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { Observable } from '@umbraco-cms/backoffice/external/rxjs';
import { createObservablePart, mergeObservables, UmbArrayState } from '@umbraco-cms/backoffice/observable-api';

interface UmbPermissionVerbResult {
	permitted: boolean | undefined;
	denyReasons: Array<UmbPermissionDenyReason>;
}

interface UmbPermissionEvaluatorVerdicts {
	alias: string;
	/** The requested verbs its type's permissions mention. Only its verdicts for these count. */
	verbs: Array<string>;
	/** `undefined` until the evaluator has answered. */
	verdicts: Record<string, UmbPermissionTypeEvaluatorVerdict> | undefined;
}

/**
 * Checks the verbs of one config where they are asked. Keeps an evaluator for each evaluator manifest whose type's
 * permissions mention a requested verb, and decides the result from the global permissions and the evaluators' verdicts.
 */
export class UmbPermissionCheckController extends UmbControllerBase {
	#registry: UmbPermissionRegistry;
	#verbs: Array<string>;
	#manifestAliases = new Set<string>();
	#evaluators = new Map<string, UmbPermissionTypeEvaluatorController>();
	#evaluatorVerdicts = new UmbArrayState<UmbPermissionEvaluatorVerdicts, unknown, undefined>(
		undefined,
		(entry) => entry.alias,
	);

	readonly result: Observable<UmbPermissionResult>;
	readonly #determinedResult: Observable<UmbPermissionResult | undefined>;

	constructor(host: UmbControllerHost, registry: UmbPermissionRegistry, config: UmbPermissionConfig) {
		super(host);
		this.#registry = registry;
		this.#verbs = [...new Set([...(config.allOf ?? []), ...(config.oneOf ?? [])])];

		this.observe(
			umbExtensionsRegistry.byType('permissionTypeEvaluator'),
			(manifests) => this.#gotManifests(manifests),
			null,
		);

		this.result = mergeObservables(
			[registry.permissionsOfType(UMB_GLOBAL_PERMISSION_TYPE), this.#evaluatorVerdicts.asObservable()],
			([globalPermissions, evaluators]) =>
				this.#combineResults(config, (verb) => this.#verbResult(verb, globalPermissions, evaluators)),
		);
		this.#determinedResult = createObservablePart(this.result, (result) =>
			result.permitted === undefined ? undefined : result,
		);
	}

	/**
	 * The first result where `permitted` isn't `undefined`.
	 * @returns {Promise<UmbPermissionResult>} The result.
	 */
	getDeterminedResult(): Promise<UmbPermissionResult> {
		return this.observe(this.#determinedResult, undefined, null).asPromise();
	}

	#gotManifests(manifests: Array<ManifestPermissionTypeEvaluator>) {
		if (!this.#evaluatorVerdicts.getValue()) {
			this.#evaluatorVerdicts.setValue([]);
		}

		this.#manifestAliases.forEach((alias) => {
			if (manifests.some((manifest) => manifest.alias === alias)) return;
			this.removeUmbControllerByAlias(this.#permissionsObserverAlias(alias));
			this.#removeEvaluator(alias);
			this.#manifestAliases.delete(alias);
		});

		manifests.forEach((manifest) => {
			if (this.#manifestAliases.has(manifest.alias)) return;
			this.#manifestAliases.add(manifest.alias);
			this.observe(
				this.#registry.permissionsOfType(manifest.forPermissionType),
				(permissions) => this.#gotPermissions(manifest, permissions),
				this.#permissionsObserverAlias(manifest.alias),
			);
		});
	}

	#gotPermissions(manifest: ManifestPermissionTypeEvaluator, permissions: Array<UmbPermission> | undefined) {
		if (!permissions) return;
		const verbs = this.#verbs.filter((verb) =>
			permissions.some((permission) => permission.allow?.includes(verb) || permission.deny?.includes(verb)),
		);
		if (verbs.length === 0) {
			this.#removeEvaluator(manifest.alias);
			return;
		}

		const existing = this.#evaluators.get(manifest.alias);
		if (existing) {
			existing.setPermissions(permissions);
			this.#evaluatorVerdicts.updateOne(manifest.alias, { verbs });
			return;
		}

		const evaluator = new UmbPermissionTypeEvaluatorController(this, manifest, this.#verbs);
		this.#evaluators.set(manifest.alias, evaluator);
		evaluator.setPermissions(permissions);
		this.#evaluatorVerdicts.appendOne({ alias: manifest.alias, verbs, verdicts: undefined });
		this.observe(
			evaluator.verdicts,
			(verdicts) => this.#evaluatorVerdicts.updateOne(manifest.alias, { verdicts }),
			this.#verdictsObserverAlias(manifest.alias),
		);
	}

	#removeEvaluator(alias: string) {
		const evaluator = this.#evaluators.get(alias);
		if (!evaluator) return;
		this.removeUmbControllerByAlias(this.#verdictsObserverAlias(alias));
		evaluator.destroy();
		this.#evaluators.delete(alias);
		this.#evaluatorVerdicts.removeOne(alias);
	}

	#permissionsObserverAlias(alias: string) {
		return `umbPermissionsObserver_${alias}`;
	}

	#verdictsObserverAlias(alias: string) {
		return `umbVerdictsObserver_${alias}`;
	}

	/**
	 * Decides one verb once every source has answered: a global deny blocks it; otherwise the verdicts of the evaluators
	 * whose type's permissions mention it decide, and a global allow decides when none of them has a verdict. A denying
	 * verdict decides before other evaluators have answered.
	 * @param {string} verb - The verb to decide.
	 * @param {Array<UmbPermission> | undefined} globalPermissions - The permissions of the global type, `undefined`
	 * while a source is pending.
	 * @param {Array<UmbPermissionEvaluatorVerdicts> | undefined} evaluators - The verdicts of the evaluators, `undefined`
	 * until the evaluator manifests are known.
	 * @returns {UmbPermissionVerbResult} The result for the verb.
	 */
	#verbResult(
		verb: string,
		globalPermissions: Array<UmbPermission> | undefined,
		evaluators: Array<UmbPermissionEvaluatorVerdicts> | undefined,
	): UmbPermissionVerbResult {
		if (!globalPermissions) {
			return { permitted: undefined, denyReasons: [] };
		}

		const globalDenies = globalPermissions.filter((permission) => permission.deny?.includes(verb));
		if (globalDenies.length > 0) {
			return {
				permitted: false,
				denyReasons: globalDenies.flatMap((permission) => (permission.denyReason ? [permission.denyReason] : [])),
			};
		}

		if (!evaluators) {
			return { permitted: undefined, denyReasons: [] };
		}

		const listing = evaluators.filter((evaluator) => evaluator.verbs.includes(verb));
		const verdicts = listing.flatMap((evaluator) => {
			const verdict = evaluator.verdicts?.[verb];
			return verdict ? [verdict] : [];
		});

		const denyingVerdicts = verdicts.filter((verdict) => !verdict.permitted);
		if (denyingVerdicts.length > 0) {
			return { permitted: false, denyReasons: denyingVerdicts.flatMap((verdict) => verdict.denyReasons ?? []) };
		}

		if (listing.some((evaluator) => evaluator.verdicts === undefined)) {
			return { permitted: undefined, denyReasons: [] };
		}

		if (verdicts.length > 0) {
			return { permitted: true, denyReasons: [] };
		}

		const globallyAllowed = globalPermissions.some((permission) => permission.allow?.includes(verb));
		return { permitted: globallyAllowed, denyReasons: [] };
	}

	/**
	 * Combines the results of the configured verbs. A denied verb decides the result before undetermined
	 * ones are known. An empty config is denied.
	 * @param {UmbPermissionConfig} config - The verbs to check.
	 * @param {(verb: string) => UmbPermissionVerbResult} getVerbResult - The result of a single verb.
	 * @returns {UmbPermissionResult} The combined result.
	 */
	#combineResults(
		config: UmbPermissionConfig,
		getVerbResult: (verb: string) => UmbPermissionVerbResult,
	): UmbPermissionResult {
		const allOf = (config.allOf ?? []).map(getVerbResult);
		const oneOf = (config.oneOf ?? []).map(getVerbResult);

		if (allOf.length === 0 && oneOf.length === 0) {
			return { permitted: false, denyReasons: [] };
		}

		const allOfPermitted = this.#allPermitted(allOf.map((result) => result.permitted));
		const oneOfPermitted = oneOf.length > 0 ? this.#anyPermitted(oneOf.map((result) => result.permitted)) : true;
		const permitted = this.#allPermitted([allOfPermitted, oneOfPermitted]);

		if (permitted !== false) {
			return { permitted, denyReasons: [] };
		}

		const denied = [...allOf, ...oneOf].filter((result) => result.permitted === false);
		return { permitted, denyReasons: this.#uniqueDenyReasons(denied.flatMap((result) => result.denyReasons)) };
	}

	/**
	 * Three-valued AND: false wins, then undefined.
	 * @param {Array<boolean | undefined>} values - The values to combine.
	 * @returns {boolean | undefined} The combined value.
	 */
	#allPermitted(values: Array<boolean | undefined>): boolean | undefined {
		if (values.includes(false)) return false;
		if (values.includes(undefined)) return undefined;
		return true;
	}

	/**
	 * Three-valued OR: true wins, then undefined.
	 * @param {Array<boolean | undefined>} values - The values to combine.
	 * @returns {boolean | undefined} The combined value.
	 */
	#anyPermitted(values: Array<boolean | undefined>): boolean | undefined {
		if (values.includes(true)) return true;
		if (values.includes(undefined)) return undefined;
		return false;
	}

	/**
	 * Removes duplicate deny reasons.
	 * @param {Array<UmbPermissionDenyReason>} reasons - The reasons.
	 * @returns {Array<UmbPermissionDenyReason>} The reasons, each once.
	 */
	#uniqueDenyReasons(reasons: Array<UmbPermissionDenyReason>): Array<UmbPermissionDenyReason> {
		const seen = new Set<string>();
		return reasons.filter((reason) => {
			const key = JSON.stringify(reason);
			if (seen.has(key)) return false;
			seen.add(key);
			return true;
		});
	}

	override destroy(): void {
		super.destroy();
		this.#evaluators.clear();
		this.#manifestAliases.clear();
		this.#evaluatorVerdicts.destroy();
	}
}
