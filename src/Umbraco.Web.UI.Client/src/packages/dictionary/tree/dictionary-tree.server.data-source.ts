import { UMB_DICTIONARY_ENTITY_TYPE, UMB_DICTIONARY_ROOT_ENTITY_TYPE } from '../entity.js';
import { UMB_DICTIONARY_FOLDER_ENTITY_TYPE } from './folder/entity.js';
import type { UmbDictionaryTreeItemModel } from './types.js';
import type {
	UmbTreeAncestorsOfRequestArgs,
	UmbTreeChildrenOfRequestArgs,
	UmbTreeItemsRequestArgs,
	UmbTreeRootItemsRequestArgs,
} from '@umbraco-cms/backoffice/tree';
import type { UmbOffsetPaginationRequestModel } from '@umbraco-cms/backoffice/utils';
import { UmbTreeServerDataSourceBase } from '@umbraco-cms/backoffice/tree';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { DictionaryTreeItemResponseModel } from '@umbraco-cms/backoffice/external/backend-api';
import { DictionaryService } from '@umbraco-cms/backoffice/external/backend-api';
import { UmbItemDataApiGetRequestController } from '@umbraco-cms/backoffice/entity-item';

/**
 * A data source for the Dictionary tree, including dictionary folders, that fetches data from the server
 * @class UmbDictionaryTreeServerDataSource
 * @augments {UmbTreeServerDataSourceBase}
 */
export class UmbDictionaryTreeServerDataSource extends UmbTreeServerDataSourceBase<
	DictionaryTreeItemResponseModel,
	UmbDictionaryTreeItemModel
> {
	/**
	 * Creates an instance of UmbDictionaryTreeServerDataSource.
	 * @param {UmbControllerHost} host - The controller host for this controller to be appended to
	 * @memberof UmbDictionaryTreeServerDataSource
	 */
	constructor(host: UmbControllerHost) {
		super(host, {
			getRootItems,
			getChildrenOf,
			getAncestorsOf,
			mapper,
		});
	}

	async getItems(args: UmbTreeItemsRequestArgs) {
		const controller = new UmbItemDataApiGetRequestController(this, {
			api: async ({ uniques }) => {
				// eslint-disable-next-line local-rules/no-direct-api-import
				const response = await DictionaryService.getTreeDictionaryBatch20({ query: { id: uniques } });
				return { data: response.data?.items ?? [] };
			},
			uniques: args.uniques,
		});

		const { data, error } = await controller.request();
		controller.destroy();

		return { data: data?.map((item) => mapper(item)), error };
	}
}

const getRootItems = async (args: UmbTreeRootItemsRequestArgs) => {
	const { skip = 0, take = 100 } = (args.paging ?? {}) as UmbOffsetPaginationRequestModel;
	// eslint-disable-next-line local-rules/no-direct-api-import
	const { data, ...rest } = await DictionaryService.getTreeDictionaryRoot20({
		query: { skip, take, foldersOnly: args.foldersOnly },
	});
	return {
		data: { ...data, totalBefore: skip, totalAfter: Math.max(data.total - skip - data.items.length, 0) },
		...rest,
	};
};

const getChildrenOf = async (args: UmbTreeChildrenOfRequestArgs) => {
	if (args.parent.unique === null) {
		return getRootItems(args);
	} else {
		const { skip = 0, take = 100 } = (args.paging ?? {}) as UmbOffsetPaginationRequestModel;
		// eslint-disable-next-line local-rules/no-direct-api-import
		const { data, ...rest } = await DictionaryService.getTreeDictionaryChildren20({
			query: { parentId: args.parent.unique, skip, take, foldersOnly: args.foldersOnly },
		});
		return {
			data: { ...data, totalBefore: skip, totalAfter: Math.max(data.total - skip - data.items.length, 0) },
			...rest,
		};
	}
};

const getAncestorsOf = (args: UmbTreeAncestorsOfRequestArgs) =>
	// eslint-disable-next-line local-rules/no-direct-api-import
	DictionaryService.getTreeDictionaryAncestors20({
		query: { descendantId: args.treeItem.unique },
	});

const getParentEntityType = (item: DictionaryTreeItemResponseModel) => {
	if (!item.parent) return UMB_DICTIONARY_ROOT_ENTITY_TYPE;
	return item.parentIsFolder ? UMB_DICTIONARY_FOLDER_ENTITY_TYPE : UMB_DICTIONARY_ENTITY_TYPE;
};

const mapper = (item: DictionaryTreeItemResponseModel): UmbDictionaryTreeItemModel => {
	return {
		unique: item.id,
		parent: {
			unique: item.parent?.id || null,
			entityType: getParentEntityType(item),
		},
		name: item.name,
		entityType: item.isFolder ? UMB_DICTIONARY_FOLDER_ENTITY_TYPE : UMB_DICTIONARY_ENTITY_TYPE,
		hasChildren: item.hasChildren,
		isFolder: item.isFolder,
		icon: item.isFolder ? 'icon-folder' : 'icon-book-alt',
	};
};
