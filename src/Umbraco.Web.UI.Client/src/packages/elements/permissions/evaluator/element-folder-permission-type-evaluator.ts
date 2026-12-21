import type { UmbElementFolderPermissionMeta } from '../types.js';
import { UmbElementPathPermissionTypeEvaluatorBase } from './element-path-permission-type-evaluator.base.js';

/**
 * Evaluates permissions of the element folder permission type: a permission with `meta.elementFolder` applies to
 * that folder and everything below it, and the nearest one on the entity's path decides before the defaults.
 */
export class UmbElementFolderPermissionTypeEvaluator extends UmbElementPathPermissionTypeEvaluatorBase<UmbElementFolderPermissionMeta> {
	protected override getBoundUnique(meta: UmbElementFolderPermissionMeta | undefined) {
		return meta?.elementFolder.unique;
	}
}

export { UmbElementFolderPermissionTypeEvaluator as api };
