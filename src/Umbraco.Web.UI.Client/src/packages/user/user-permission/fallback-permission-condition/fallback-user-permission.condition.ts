import type { UmbFallbackUserPermissionConditionConfig } from './types.js';
import { UMB_CURRENT_USER_CONTEXT } from '@umbraco-cms/backoffice/current-user';
import type { UmbConditionControllerArguments, UmbExtensionCondition } from '@umbraco-cms/backoffice/extension-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbConditionBase } from '@umbraco-cms/backoffice/extension-registry';
import { UmbDeprecation } from '@umbraco-cms/backoffice/utils';

let hasWarnedDeprecation = false;

/**
 * @deprecated Deprecated since v17. Use `Umb.Condition.Permission` (`UMB_PERMISSION_CONDITION_ALIAS`) instead. Scheduled for removal in Umbraco 22.
 */
export class UmbFallbackUserPermissionCondition
	extends UmbConditionBase<UmbFallbackUserPermissionConditionConfig>
	implements UmbExtensionCondition
{
	constructor(
		host: UmbControllerHost,
		args: UmbConditionControllerArguments<UmbFallbackUserPermissionConditionConfig>,
	) {
		super(host, args);

		if (!hasWarnedDeprecation) {
			hasWarnedDeprecation = true;
			new UmbDeprecation({
				deprecated: 'The condition `Umb.Condition.UserPermission.Fallback` is deprecated.',
				removeInVersion: '22.0.0',
				solution: 'Use `Umb.Condition.Permission` with the same `allOf`/`oneOf` config instead.',
			}).warn();
		}

		this.consumeContext(UMB_CURRENT_USER_CONTEXT, (context) => {
			this.observe(
				context?.currentUser,
				(currentUser) => {
					const fallbackPermissions = currentUser?.fallbackPermissions || [];
					this.#check(fallbackPermissions);
				},
				'umbUserFallbackPermissionConditionObserver',
			);
		});
	}

	#check(verbs: Array<string>) {
		/* we default to true se we don't require both allOf and oneOf to be defined
		 but they can be combined for more complex scenarios */
		let allOfPermitted = true;
		let oneOfPermitted = true;

		// check if all of the verbs are present
		if (this.config.allOf?.length) {
			allOfPermitted = this.config.allOf.every((verb) => verbs.includes(verb));
		}

		// check if at least one of the verbs is present
		if (this.config.oneOf?.length) {
			oneOfPermitted = this.config.oneOf.some((verb) => verbs.includes(verb));
		}

		// if neither allOf or oneOf is defined we default to false
		if (!allOfPermitted && !oneOfPermitted) {
			allOfPermitted = false;
			oneOfPermitted = false;
		}

		this.permitted = allOfPermitted && oneOfPermitted;
	}
}

export { UmbFallbackUserPermissionCondition as api };
