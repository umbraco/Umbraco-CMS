import type { UmbElementPermissionMeta } from '../types.js';
import { UmbElementPathPermissionTypeEvaluatorBase } from './element-path-permission-type-evaluator.base.js';

/**
 * Evaluates permissions of the element permission type: a permission with `meta.element` applies to that element,
 * and the nearest one on the entity's path decides before the defaults.
 */
export class UmbElementPermissionTypeEvaluator extends UmbElementPathPermissionTypeEvaluatorBase<UmbElementPermissionMeta> {
	protected override getBoundUnique(meta: UmbElementPermissionMeta | undefined) {
		return meta?.element.unique;
	}
}

export { UmbElementPermissionTypeEvaluator as api };
