import { UMB_EXTENSION_COLLECTION_EXTENSION_TYPE_FILTER_ALIAS } from './filter/constants.js';
import type { UmbExtensionCollectionFilterModel, UmbExtensionCollectionItemModel } from './types.js';
import { UmbDefaultCollectionContext } from '@umbraco-cms/backoffice/collection';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

const UMB_EXTENSION_COLLECTION_VIEW_TABLE = 'Umb.CollectionView.Extension.Table';

export class UmbExtensionCollectionContext extends UmbDefaultCollectionContext<
	UmbExtensionCollectionItemModel,
	UmbExtensionCollectionFilterModel
> {
	constructor(host: UmbControllerHost) {
		super(host, UMB_EXTENSION_COLLECTION_VIEW_TABLE);
	}

	protected override async _getFilterArgs(): Promise<Record<string, any>> {
		const args: Record<string, any> = {};

		const extensionTypes = await this.filtering.getActiveFilterValuesByAlias<string>(
			UMB_EXTENSION_COLLECTION_EXTENSION_TYPE_FILTER_ALIAS,
		);
		if (extensionTypes.length) args.extensionTypes = extensionTypes;

		return args;
	}
}

export { UmbExtensionCollectionContext as api };
