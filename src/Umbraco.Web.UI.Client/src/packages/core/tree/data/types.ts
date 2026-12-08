import type { UmbTreeItemModel } from '../types.js';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';
import type { UmbItemDataResolver } from '@umbraco-cms/backoffice/entity-item';
import type { UmbOffsetPaginationRequestModel, UmbTargetPaginationRequestModel } from '@umbraco-cms/backoffice/utils';

export interface UmbTreeRootItemsRequestArgs {
	foldersOnly?: boolean;
	paging?: UmbOffsetPaginationRequestModel | UmbTargetPaginationRequestModel;
}

export interface UmbTreeChildrenOfRequestArgs {
	parent: UmbEntityModel;
	foldersOnly?: boolean;
	paging?: UmbOffsetPaginationRequestModel | UmbTargetPaginationRequestModel;
}

export interface UmbTreeAncestorsOfRequestArgs {
	treeItem: {
		unique: string;
		entityType: string;
	};
}

/**
 * Arguments for requesting the ancestors of several tree items.
 * @interface UmbAncestorsOfTreeItemsRequestArgs
 */
export interface UmbAncestorsOfTreeItemsRequestArgs {
	/**
	 * The tree items to request the ancestors of.
	 */
	treeItems: Array<{
		unique: string;
		entityType: string;
	}>;
}

/**
 * The ancestors of a tree item, ordered from the root down. The item itself is not included.
 * @interface UmbAncestorsOfTreeItemModel
 * @template TreeItemType
 */
export interface UmbAncestorsOfTreeItemModel<TreeItemType extends UmbTreeItemModel = UmbTreeItemModel> {
	treeItem: {
		unique: string;
		entityType: string;
	};
	ancestors: Array<TreeItemType>;
}

/**
 * Arguments for requesting specific tree items.
 * @interface UmbTreeItemsRequestArgs
 */
export interface UmbTreeItemsRequestArgs {
	/**
	 * The uniques of the tree items to request.
	 */
	uniques: Array<string>;
}

export interface UmbCreateTreeItemDataResolverArgs {
	entityType: string;
}

// eslint-disable-next-line @typescript-eslint/no-empty-object-type
export interface UmbTreeItemDataResolver<
	TreeItemType extends UmbTreeItemModel = UmbTreeItemModel,
> extends UmbItemDataResolver<TreeItemType> {}
