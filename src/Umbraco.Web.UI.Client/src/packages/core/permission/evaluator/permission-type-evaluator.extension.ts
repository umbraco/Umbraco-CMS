import type { UmbPermissionTypeEvaluatorApi } from './types.js';
import type { ManifestApi } from '@umbraco-cms/backoffice/extension-api';

export interface ManifestPermissionTypeEvaluator extends ManifestApi<UmbPermissionTypeEvaluatorApi> {
	type: 'permissionTypeEvaluator';
	/**
	 * The type of the permissions it receives. The registry creates it where a checked verb is mentioned in the `allow`
	 * or `deny` of a permission of this type, and only counts its verdicts for those verbs.
	 */
	forPermissionType: string;
}

declare global {
	interface UmbExtensionManifestMap {
		UmbPermissionTypeEvaluator: ManifestPermissionTypeEvaluator;
	}
}
