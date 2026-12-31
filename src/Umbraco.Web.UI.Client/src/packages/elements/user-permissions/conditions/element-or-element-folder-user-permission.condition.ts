import { UmbElementFolderUserPermissionCondition } from '../../folder/user-permissions/conditions/element-folder-user-permission.condition.js';
import { UMB_ELEMENT_FOLDER_USER_PERMISSION_CONDITION_ALIAS } from '../../folder/user-permissions/conditions/constants.js';
import type { UmbElementOrElementFolderUserPermissionConditionConfig } from './types.js';
import { UMB_ELEMENT_USER_PERMISSION_CONDITION_ALIAS } from './constants.js';
import { UmbElementUserPermissionCondition } from './element-user-permission.condition.js';
import { UmbConditionBase } from '@umbraco-cms/backoffice/extension-registry';
import { UmbDeprecation } from '@umbraco-cms/backoffice/utils';
import type { UmbConditionControllerArguments, UmbExtensionCondition } from '@umbraco-cms/backoffice/extension-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

let hasWarnedDeprecation = false;

/**
 * @deprecated Deprecated since v18. Use `Umb.Condition.Permission` (`UMB_PERMISSION_CONDITION_ALIAS`) instead. Scheduled for removal in Umbraco 22.
 */
export class UmbElementOrElementFolderUserPermissionCondition
	extends UmbConditionBase<UmbElementOrElementFolderUserPermissionConditionConfig>
	implements UmbExtensionCondition
{
	#elementCondition: UmbElementUserPermissionCondition | undefined;
	#folderCondition: UmbElementFolderUserPermissionCondition | undefined;

	constructor(
		host: UmbControllerHost,
		args: UmbConditionControllerArguments<UmbElementOrElementFolderUserPermissionConditionConfig>,
	) {
		super(host, args);

		if (!hasWarnedDeprecation) {
			hasWarnedDeprecation = true;
			new UmbDeprecation({
				deprecated: 'The condition `Umb.Condition.UserPermission.ElementOrElementFolder` is deprecated.',
				removeInVersion: '22.0.0',
				solution:
					'Use `Umb.Condition.Permission` with `oneOf` listing the element verb and the element folder verb instead.',
			}).warn();
		}

		if (this.config.element) {
			this.#elementCondition = new UmbElementUserPermissionCondition(this, {
				host: this,
				config: { alias: UMB_ELEMENT_USER_PERMISSION_CONDITION_ALIAS, ...this.config.element },
				onChange: () => this.#evaluate(),
			});
		}

		if (this.config.folder) {
			this.#folderCondition = new UmbElementFolderUserPermissionCondition(this, {
				host: this,
				config: { alias: UMB_ELEMENT_FOLDER_USER_PERMISSION_CONDITION_ALIAS, ...this.config.folder },
				onChange: () => this.#evaluate(),
			});
		}
	}

	#evaluate() {
		const results = [this.#elementCondition, this.#folderCondition]
			.filter((condition) => condition !== undefined)
			.map((condition) => condition.permitted);

		if (results.includes(true)) {
			this.permitted = true;
		} else if (!results.includes(undefined)) {
			this.permitted = false;
		}
	}
}

export { UmbElementOrElementFolderUserPermissionCondition as api };
