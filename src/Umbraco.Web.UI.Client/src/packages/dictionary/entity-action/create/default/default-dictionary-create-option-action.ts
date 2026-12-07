import { UMB_CREATE_DICTIONARY_WORKSPACE_PATH_PATTERN } from '../../../workspace/paths.js';
import { UmbEntityCreateOptionActionBase } from '@umbraco-cms/backoffice/entity-create-option-action';
import type { MetaEntityCreateOptionAction } from '@umbraco-cms/backoffice/entity-create-option-action';

export class UmbDefaultDictionaryCreateOptionAction extends UmbEntityCreateOptionActionBase<MetaEntityCreateOptionAction> {
	override async getHref() {
		return UMB_CREATE_DICTIONARY_WORKSPACE_PATH_PATTERN.generateAbsolute({
			parentEntityType: this.args.entityType,
			parentUnique: this.args.unique ?? 'null',
		});
	}
}

export { UmbDefaultDictionaryCreateOptionAction as api };
