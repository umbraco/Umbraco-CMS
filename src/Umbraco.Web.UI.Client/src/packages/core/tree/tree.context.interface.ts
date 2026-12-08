import type { ManifestTree, UmbTreeItemModel, UmbTreeRootModel, UmbTreeStartNode } from './types.js';
import type { UmbTreeExpansionManager } from './expansion-manager/index.js';
import type { UmbTreeExpansionModel } from './expansion-manager/types.js';
import type { UmbTreeItemActiveManager } from './active-manager/tree-active-manager.js';
import type { UmbTreeRepository } from './data/tree-repository.interface.js';
import type { UmbTreeRootItemsRequestArgs } from './data/types.js';
import type { UmbTreeViewManager } from './view/tree-view.manager.js';
import type { UmbContextBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbInteractionMemoryManager } from '@umbraco-cms/backoffice/interaction-memory';
import type { Observable } from '@umbraco-cms/backoffice/observable-api';
import type {
	UmbPaginationManager,
	UmbSelectionManager,
	UmbTargetPaginationManager,
} from '@umbraco-cms/backoffice/utils';

export interface UmbTreeContext<
	TreeItemType extends UmbTreeItemModel = UmbTreeItemModel,
	TreeRootType extends UmbTreeRootModel = UmbTreeRootModel,
	RequestArgsType extends UmbTreeRootItemsRequestArgs = UmbTreeRootItemsRequestArgs,
> extends UmbContextBase {
	manifest: ManifestTree | undefined;

	readonly activeManager: UmbTreeItemActiveManager;
	readonly interactionMemory?: UmbInteractionMemoryManager;
	readonly view?: UmbTreeViewManager;

	readonly treeRoot: Observable<TreeRootType | undefined>;
	readonly hideTreeRoot: Observable<boolean | undefined>;
	readonly expandTreeRoot: Observable<boolean | undefined>;
	readonly hideTreeItemActions?: Observable<boolean>;
	readonly isMenu?: Observable<boolean | undefined>;
	readonly selectOnly?: Observable<boolean | undefined>;
	readonly drillable?: Observable<boolean>;

	selectableFilter?(item: TreeItemType): boolean;
	/**
	 * @deprecated Deprecated since v17. The built-in tree does not apply this option. Use `selectableFilter` to prevent items from being selected instead. Scheduled for removal in Umbraco 21.
	 */
	filter?(item: TreeItemType): boolean;

	readonly selection: UmbSelectionManager;
	readonly expansion: UmbTreeExpansionManager;

	readonly rootItems: Observable<TreeItemType[]>;
	readonly currentPageItems?: Observable<TreeItemType[]>;
	readonly hasChildren: Observable<boolean>;
	readonly pagination: UmbPaginationManager;
	readonly targetPagination: UmbTargetPaginationManager;
	readonly startNode: Observable<UmbTreeStartNode | undefined>;
	readonly startNodes?: Observable<Array<UmbTreeStartNode>>;
	readonly foldersOnly: Observable<boolean>;
	readonly additionalRequestArgs: Observable<Partial<RequestArgsType> | object>;
	readonly isLoading?: Observable<boolean>;
	/**
	 * The error of the latest request for the children, or `undefined` when it succeeded.
	 */
	readonly error?: Observable<Error | undefined>;
	readonly isLoadingPrevChildren: Observable<boolean>;
	readonly isLoadingNextChildren: Observable<boolean>;

	getRepository(): UmbTreeRepository | undefined;

	open?(item: TreeItemType): void;

	loadTree(): void;
	reloadTree(): void;
	loadPage?(pageNumber: number): void;
	loadMore(): void;
	loadPrevItems(): void;
	loadNextItems(): void;

	setHideTreeRoot(hideTreeRoot: boolean): void;
	getHideTreeRoot(): boolean;

	setHideTreeItemActions?(value: boolean): void;
	getHideTreeItemActions?(): boolean;

	setSelectOnly?(value: boolean | undefined): void;
	getSelectOnly?(): boolean;

	setIsMenu?(value: boolean): void;
	getIsMenu?(): boolean;

	setDrillable?(value: boolean): void;
	getDrillable?(): boolean;

	setStartNode(startNode: UmbTreeStartNode | undefined): void;
	getStartNode(): UmbTreeStartNode | undefined;

	setStartNodes?(startNodes: Array<UmbTreeStartNode> | undefined): void;
	getStartNodes?(): Array<UmbTreeStartNode>;

	setFoldersOnly(foldersOnly: boolean): void;
	getFoldersOnly(): boolean;

	updateAdditionalRequestArgs(args: Partial<RequestArgsType>): void;
	getAdditionalRequestArgs(): Partial<RequestArgsType> | undefined;

	setExpansion(data: UmbTreeExpansionModel): void;
	getExpansion(): UmbTreeExpansionModel;

	setExpandTreeRoot(expandTreeRoot: boolean): void;
	getExpandTreeRoot(): boolean | undefined;
}
