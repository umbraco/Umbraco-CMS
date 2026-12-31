import { UMB_GLOBAL_PERMISSION_TYPE } from '../constants.js';
import type { ManifestPermissionTypeEvaluator } from '../evaluator/permission-type-evaluator.extension.js';
import type { UmbPermissionTypeEvaluatorResult } from '../evaluator/types.js';
import type { UmbPermission, UmbPermissionConfig, UmbPermissionDenyReason, UmbPermissionDecision } from '../types.js';
import type { UmbPermissionRegistry } from './permission.registry.js';
import { UmbPermissionTypeEvaluatorController } from './permission-type-evaluator.controller.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { Observable } from '@umbraco-cms/backoffice/external/rxjs';
import { createObservablePart, mergeObservables, UmbArrayState } from '@umbraco-cms/backoffice/observable-api';

interface UmbPermissionVerbDecision {
	permitted: boolean | undefined;
	denyReasons: Array<UmbPermissionDenyReason>;
}

interface UmbPermissionEvaluatorResults {
	alias: string;
	/** The requested verbs its type's permissions mention. Only its results for these count. */
	verbs: Array<string>;
	/** `undefined` until the evaluator has answered. */
	results: Record<string, UmbPermissionTypeEvaluatorResult> | undefined;
}

/**
 * Checks the verbs of one config where they are asked. Keeps an evaluator for each evaluator manifest whose type's
 * permissions mention a requested verb, and decides from the global permissions and the evaluators' results.
 */
export class UmbPermissionCheckController extends UmbControllerBase {
	/** Keyed by the list `permissionsOfType()` emits, which every check of the type receives. */
	static #mentionedVerbsByPermissions = new WeakMap<Array<UmbPermission>, Set<string>>();
	/** Shared by every check, so a registry change is filtered once instead of once per check. */
	static #evaluatorManifests = createObservablePart(
		umbExtensionsRegistry.byType('permissionTypeEvaluator'),
		(manifests) => manifests,
		(previous, current) => previous === current,
	);

	#registry: UmbPermissionRegistry;
	#verbs: Array<string>;
	#manifestAliases = new Set<string>();
	#evaluators = new Map<string, UmbPermissionTypeEvaluatorController>();
	#evaluatorResults = new UmbArrayState<UmbPermissionEvaluatorResults, unknown, undefined>(
		undefined,
		(entry) => entry.alias,
	);

	readonly decision: Observable<UmbPermissionDecision>;
	readonly #determinedDecision: Observable<UmbPermissionDecision | undefined>;

	constructor(host: UmbControllerHost, registry: UmbPermissionRegistry, config: UmbPermissionConfig) {
		super(host);
		this.#registry = registry;
		this.#verbs = [...new Set([...(config.allOf ?? []), ...(config.oneOf ?? [])])];

		this.observe(UmbPermissionCheckController.#evaluatorManifests, (manifests) => this.#gotManifests(manifests), null);

		this.decision = mergeObservables(
			[registry.permissionsOfType(UMB_GLOBAL_PERMISSION_TYPE), this.#evaluatorResults.asObservable()],
			([globalPermissions, evaluators]) =>
				this.#combineVerbDecisions(config, (verb) => this.#verbDecision(verb, globalPermissions, evaluators)),
		);
		this.#determinedDecision = createObservablePart(this.decision, (decision) =>
			decision.permitted === undefined ? undefined : decision,
		);
	}

	/**
	 * The first decision where `permitted` isn't `undefined`.
	 * @returns {Promise<UmbPermissionDecision>} The decision.
	 */
	getDecision(): Promise<UmbPermissionDecision> {
		return this.observe(this.#determinedDecision, undefined, null).asPromise();
	}

	#gotManifests(manifests: Array<ManifestPermissionTypeEvaluator>) {
		if (!this.#evaluatorResults.getValue()) {
			this.#evaluatorResults.setValue([]);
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
		const mentionedVerbs = this.#getMentionedVerbs(permissions);
		const verbs = this.#verbs.filter((verb) => mentionedVerbs.has(verb));
		if (verbs.length === 0) {
			this.#removeEvaluator(manifest.alias);
			return;
		}

		const existing = this.#evaluators.get(manifest.alias);
		if (existing) {
			existing.setPermissions(permissions);
			this.#evaluatorResults.updateOne(manifest.alias, { verbs });
			return;
		}

		const evaluator = new UmbPermissionTypeEvaluatorController(this, manifest, this.#verbs);
		this.#evaluators.set(manifest.alias, evaluator);
		evaluator.setPermissions(permissions);
		this.#evaluatorResults.appendOne({ alias: manifest.alias, verbs, results: undefined });
		this.observe(
			evaluator.results,
			(results) => this.#evaluatorResults.updateOne(manifest.alias, { results }),
			this.#resultsObserverAlias(manifest.alias),
		);
	}

	/**
	 * The verbs mentioned in the `allow` or `deny` of the permissions, worked out once per list.
	 * @param {Array<UmbPermission>} permissions - The permissions of one type.
	 * @returns {Set<string>} The mentioned verbs.
	 */
	#getMentionedVerbs(permissions: Array<UmbPermission>): Set<string> {
		let verbs = UmbPermissionCheckController.#mentionedVerbsByPermissions.get(permissions);
		if (!verbs) {
			verbs = new Set(permissions.flatMap((permission) => [...(permission.allow ?? []), ...(permission.deny ?? [])]));
			UmbPermissionCheckController.#mentionedVerbsByPermissions.set(permissions, verbs);
		}
		return verbs;
	}

	#removeEvaluator(alias: string) {
		const evaluator = this.#evaluators.get(alias);
		if (!evaluator) return;
		this.removeUmbControllerByAlias(this.#resultsObserverAlias(alias));
		evaluator.destroy();
		this.#evaluators.delete(alias);
		this.#evaluatorResults.removeOne(alias);
	}

	#permissionsObserverAlias(alias: string) {
		return `umbPermissionsObserver_${alias}`;
	}

	#resultsObserverAlias(alias: string) {
		return `umbResultsObserver_${alias}`;
	}

	/**
	 * Decides one verb once every source has answered: a global deny blocks it; otherwise the results of the evaluators
	 * whose type's permissions mention it decide, and a global allow decides when none of them has a result. A denying
	 * result decides before other evaluators have answered.
	 * @param {string} verb - The verb to decide.
	 * @param {Array<UmbPermission> | undefined} globalPermissions - The permissions of the global type, `undefined`
	 * while a source is pending.
	 * @param {Array<UmbPermissionEvaluatorResults> | undefined} evaluators - The results of the evaluators, `undefined`
	 * until the evaluator manifests are known.
	 * @returns {UmbPermissionVerbDecision} The decision for the verb.
	 */
	#verbDecision(
		verb: string,
		globalPermissions: Array<UmbPermission> | undefined,
		evaluators: Array<UmbPermissionEvaluatorResults> | undefined,
	): UmbPermissionVerbDecision {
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
		const evaluatorResults = listing.flatMap((evaluator) => {
			const evaluatorResult = evaluator.results?.[verb];
			return evaluatorResult ? [evaluatorResult] : [];
		});

		const denyingEvaluatorResults = evaluatorResults.filter((evaluatorResult) => !evaluatorResult.permitted);
		if (denyingEvaluatorResults.length > 0) {
			return {
				permitted: false,
				denyReasons: denyingEvaluatorResults.flatMap((evaluatorResult) => evaluatorResult.denyReasons ?? []),
			};
		}

		if (listing.some((evaluator) => evaluator.results === undefined)) {
			return { permitted: undefined, denyReasons: [] };
		}

		if (evaluatorResults.length > 0) {
			return { permitted: true, denyReasons: [] };
		}

		const globallyAllowed = globalPermissions.some((permission) => permission.allow?.includes(verb));
		return { permitted: globallyAllowed, denyReasons: [] };
	}

	/**
	 * Combines the decisions of the configured verbs. A denied verb decides before undetermined
	 * ones are known. An empty config is denied.
	 * @param {UmbPermissionConfig} config - The verbs to check.
	 * @param {(verb: string) => UmbPermissionVerbDecision} getVerbDecision - The decision for a single verb.
	 * @returns {UmbPermissionDecision} The combined decision.
	 */
	#combineVerbDecisions(
		config: UmbPermissionConfig,
		getVerbDecision: (verb: string) => UmbPermissionVerbDecision,
	): UmbPermissionDecision {
		const allOf = (config.allOf ?? []).map(getVerbDecision);
		const oneOf = (config.oneOf ?? []).map(getVerbDecision);

		if (allOf.length === 0 && oneOf.length === 0) {
			return { permitted: false, denyReasons: [] };
		}

		const allOfPermitted = this.#allPermitted(allOf.map((decision) => decision.permitted));
		const oneOfPermitted = oneOf.length > 0 ? this.#anyPermitted(oneOf.map((decision) => decision.permitted)) : true;
		const permitted = this.#allPermitted([allOfPermitted, oneOfPermitted]);

		if (permitted !== false) {
			return { permitted, denyReasons: [] };
		}

		const denied = [...allOf, ...oneOf].filter((decision) => decision.permitted === false);
		return { permitted, denyReasons: this.#uniqueDenyReasons(denied.flatMap((decision) => decision.denyReasons)) };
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
		this.#evaluatorResults.destroy();
	}
}
