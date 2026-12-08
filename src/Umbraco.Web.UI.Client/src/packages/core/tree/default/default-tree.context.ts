import { UmbTreeItemOpenEvent } from '../tree-item/events/tree-item-open.event.js';
import { UmbTreeItemActiveManager } from '../active-manager/tree-active-manager.js';
import { UmbTreeExpansionManager } from '../expansion-manager/index.js';
import { UmbTreeViewManager } from '../view/tree-view.manager.js';
import { UmbTreeItemChildrenManager } from '../tree-item/tree-item-children.manager.js';
import { UmbTreeItemTargetExpansionManager } from '../tree-item/tree-item-expansion.manager.js';
import { UMB_TREE_CONTEXT } from '../tree.context.token.js';
import type { ManifestTree } from '../extensions/types.js';
import type { UmbTreeContext } from '../tree.context.interface.js';
import type { UmbTreeExpansionModel } from '../expansion-manager/types.js';
import type { UmbTreeItemModel, UmbTreeRootModel, UmbTreeStartNode } from '../types.js';
import type { UmbTreeRepository } from '../data/index.js';
import type { UmbTreeRootItemsRequestArgs } from '../data/types.js';
import { UmbBooleanState, UmbObjectState } from '@umbraco-cms/backoffice/observable-api';
import { UmbContextBase } from '@umbraco-cms/backoffice/class-api';
import { UmbDeprecation, UmbSelectionManager, debounce } from '@umbraco-cms/backoffice/utils';
import { UmbInteractionMemoryManager } from '@umbraco-cms/backoffice/interaction-memory';
import { UmbExtensionApiInitializer } from '@umbraco-cms/backoffice/extension-api';
import { umbExtensionsRegistry, type ManifestRepository } from '@umbraco-cms/backoffice/extension-registry';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbEntityContext } from '@umbraco-cms/backoffice/entity';
import type { UmbEntityUnique } from '@umbraco-cms/backoffice/entity';

export class UmbDefaultTreeContext<
	TreeItemType extends UmbTreeItemModel,
	TreeRootType extends UmbTreeRootModel,
	RequestArgsType extends UmbTreeRootItemsRequestArgs = UmbTreeRootItemsRequestArgs,
>
	extends UmbContextBase
	implements UmbTreeContext<TreeItemType, TreeRootType, RequestArgsType>
{
	#treeRoot = new UmbObjectState<TreeRootType | undefined>(undefined);
	public readonly treeRoot = this.#treeRoot.asObservable();

	#entityContext = new UmbEntityContext(this);

	public selectableFilter?: (item: TreeItemType) => boolean = () => true;

	#hasWarnedFilterDeprecation = false;

	/**
	 * @deprecated Deprecated since v17. The built-in tree does not apply this option. Use `selectableFilter` to prevent items from being selected instead. Scheduled for removal in Umbraco 21.
	 */
	public set filter(value: ((item: TreeItemType) => boolean) | undefined) {
		if (value && !this.#hasWarnedFilterDeprecation) {
			this.#hasWarnedFilterDeprecation = true;
			new UmbDeprecation({
				deprecated: 'The `filter` property of UmbDefaultTreeContext is not applied by the built-in tree.',
				removeInVersion: '21.0.0',
				solution: 'Use `selectableFilter` to prevent items from being selected instead.',
			}).warn();
		}
		this.#filter = value;
	}
	public get filter(): ((item: TreeItemType) => boolean) | undefined {
		return this.#filter ?? (() => true);
	}
	#filter?: (item: TreeItemType) => boolean;

	public readonly selection = new UmbSelectionManager(this);
	public readonly expansion = new UmbTreeExpansionManager(this);
	public readonly interactionMemory = new UmbInteractionMemoryManager(this);
	public readonly view = new UmbTreeViewManager(this, { interactionMemoryManager: this.interactionMemory });

	#hideTreeRoot = new UmbBooleanState(false);
	public readonly hideTreeRoot = this.#hideTreeRoot.asObservable();

	#hideTreeItemActions = new UmbBooleanState(false);
	public readonly hideTreeItemActions = this.#hideTreeItemActions.asObservable();

	#selectOnly = new UmbBooleanState(undefined);
	public readonly selectOnly = this.#selectOnly.asObservable();

	#selectOnlyConfig?: boolean;

	#isMenu = new UmbBooleanState(undefined);
	public readonly isMenu = this.#isMenu.asObservable();

	#drillable = new UmbBooleanState(false);
	/**
	 * Whether opening an item takes the user into it. A property of the host, so it is the same for every item in the
	 * tree.
	 *
	 * Off unless the host declares otherwise: a tree that can do no more than expand and collapse is the common case,
	 * and the one where offering to drill into an item would strand everything below it.
	 */
	public readonly drillable = this.#drillable.asObservable();

	#expandTreeRoot = new UmbBooleanState(undefined);
	public readonly expandTreeRoot = this.#expandTreeRoot.asObservable();

	#treeItemChildrenManager = new UmbTreeItemChildrenManager<TreeItemType, TreeRootType, RequestArgsType>(this);
	public readonly rootItems = this.#treeItemChildrenManager.children;
	public readonly currentPageItems = this.#treeItemChildrenManager.currentPageChildren;
	public readonly hasChildren = this.#treeItemChildrenManager.hasChildren;
	public readonly pagination = this.#treeItemChildrenManager.offsetPagination;
	public readonly targetPagination = this.#treeItemChildrenManager.targetPagination;
	public readonly startNode = this.#treeItemChildrenManager.startNode;
	public readonly startNodes = this.#treeItemChildrenManager.startNodes;
	public readonly foldersOnly = this.#treeItemChildrenManager.foldersOnly;
	public readonly additionalRequestArgs = this.#treeItemChildrenManager.additionalRequestArgs;
	public readonly isLoading = this.#treeItemChildrenManager.isLoading;
	public readonly error = this.#treeItemChildrenManager.error;
	public readonly isLoadingPrevChildren = this.#treeItemChildrenManager.isLoadingPrevChildren;
	public readonly isLoadingNextChildren = this.#treeItemChildrenManager.isLoadingNextChildren;

	#treeItemExpansionManager = new UmbTreeItemTargetExpansionManager<TreeItemType, TreeRootType>(this, {
		childrenManager: this.#treeItemChildrenManager,
		targetPaginationManager: this.targetPagination,
	});

	readonly activeManager = new UmbTreeItemActiveManager(this);

	#manifest?: ManifestTree;
	#repository?: UmbTreeRepository<TreeItemType, TreeRootType>;

	#initResolver?: () => void;
	#initialized = false;

	#init = new Promise<void>((resolve) => {
		if (this.#initialized) {
			resolve();
		} else {
			this.#initResolver = resolve;
		}
	});

	constructor(host: UmbControllerHost) {
		super(host, UMB_TREE_CONTEXT);
		this.#treeItemChildrenManager.setTakeSize(100);

		// Auto-enable selectOnly when a selection exists and it was not explicitly set.
		this.observe(
			this.selection.selection,
			(selection) => {
				if (this.#selectOnlyConfig === undefined) {
					this.#selectOnly.setValue((selection?.length ?? 0) > 0);
				}
			},
			null,
		);
	}

	// TODO: find a generic way to do this
	#checkIfInitialized() {
		if (this.#repository) {
			this.#initialized = true;
			this.#initResolver?.();
		}
	}

	/**
	 * Sets the manifest
	 * @param {ManifestTree} manifest - The tree manifest
	 * @memberof UmbDefaultTreeContext
	 */
	public set manifest(manifest: ManifestTree | undefined) {
		if (this.#manifest === manifest) return;
		this.#manifest = manifest;
		if (manifest?.alias) {
			this.view.setTreeAlias(manifest.alias);
		}
		this.#observeRepository(this.#manifest?.meta.repositoryAlias);
	}
	public get manifest() {
		return this.#manifest;
	}

	/**
	 * Returns the manifest.
	 * @returns {ManifestTree} The tree manifest
	 * @memberof UmbDefaultTreeContext
	 * @deprecated Use the `.manifest` property instead.
	 */
	public getManifest() {
		new UmbDeprecation({
			removeInVersion: '18.0.0',
			deprecated: 'getManifest',
			solution: 'Use .manifest property instead',
		}).warn();
		return this.#manifest;
	}

	public getRepository() {
		return this.#repository;
	}

	public open(item: TreeItemType): void {
		// The tree root has a null unique and is not a navigable target, so opening it is a no-op.
		const unique = item.unique as UmbEntityUnique;
		if (unique === null || unique === undefined) return;
		this.getHostElement().dispatchEvent(new UmbTreeItemOpenEvent({ unique, entityType: item.entityType }));
	}

	/**
	 * Loads the tree
	 * @memberof UmbDefaultTreeContext
	 */
	// TODO: debouncing the load tree method because multiple props can be set at the same time
	// that would trigger multiple loadTree calls. This is a temporary solution to avoid that.
	public loadTree = debounce(() => this.#debouncedLoadTree(), 100);

	/**
	 * Reloads the tree in its current expansion state
	 * @memberof UmbDefaultTreeContext
	 */
	// TODO: debouncing the load tree method because multiple props can be set at the same time
	// that would trigger multiple loadTree calls. This is a temporary solution to avoid that.
	public reloadTree = debounce(() => this.#debouncedLoadTree(true), 100);

	/**
	 * Reloads the tree
	 * @param {number} pageNumber - The page number to load
	 * @memberof UmbDefaultTreeContext
	 * @returns {Promise<void>}
	 */
	public loadPage = (pageNumber: number): Promise<void> => this.#treeItemChildrenManager.loadPage(pageNumber);

	public loadMore = (): Promise<void> => this.#treeItemChildrenManager.loadNextChildren();

	/**
	 * Load previous items of the tree item
	 * @memberof UmbDefaultTreeContext
	 * @returns {Promise<void>}
	 */
	public loadPrevItems = (): Promise<void> => this.#treeItemChildrenManager.loadPrevChildren();

	/**
	 * Load next items of the tree item
	 * @memberof UmbDefaultTreeContext
	 * @returns {Promise<void>}
	 */
	public loadNextItems = (): Promise<void> => this.#treeItemChildrenManager.loadNextChildren();

	async #debouncedLoadTree(reload = false) {
		await this.#init;

		const hasStartNode = this.getStartNode() !== undefined || this.getStartNodes().length > 0;
		const hideTreeRoot = this.getHideTreeRoot();

		// Always load the tree root entity, even when the root node is hidden or we are drilled
		// into a start node. The root entity is required to wire up the target/expansion handling
		// at root level: the tree's expansion manager only starts observing once it has been given
		// the root tree item, which is what lets a deep-link / breadcrumb target paginate the root.
		this.#loadTreeRoot(reload);

		// Load children when drilled into a node, when the root is hidden, or when
		// the root is pre-expanded — all cases where children must be immediately visible.
		if (hasStartNode || hideTreeRoot || this.getExpandTreeRoot()) {
			if (reload) {
				this.#treeItemChildrenManager.reloadChildren();
			} else {
				this.#treeItemChildrenManager.loadChildren();
			}
		}
	}

	async #loadTreeRoot(reload = false) {
		await this.#init;

		const { data } = await this.#repository!.requestTreeRoot();

		if (data) {
			this.#treeRoot.setValue(data);
			this.#treeItemChildrenManager.setTreeItem(data);
			this.#treeItemExpansionManager.setTreeItem(data);
			if (!this.getStartNode()) {
				this.#entityContext.setEntityType(data.entityType);
				this.#entityContext.setUnique(data.unique);
			}
			this.pagination.setTotalItems(1);

			if (!reload) {
				if (this.getExpandTreeRoot()) {
					this.#toggleTreeRootExpansion(true);
				}
			}
		}
	}

	setHideTreeItemActions(value: boolean) {
		this.#hideTreeItemActions.setValue(value);
	}

	getHideTreeItemActions(): boolean {
		return this.#hideTreeItemActions.getValue();
	}

	setSelectOnly(value: boolean | undefined) {
		this.#selectOnlyConfig = value;
		// If undefined (auto-detect), compute from current selection so re-renders don't reset the auto-detected state.
		this.#selectOnly.setValue(value ?? (this.selection.getSelection()?.length ?? 0) > 0);
	}

	getSelectOnly(): boolean {
		return this.#selectOnly.getValue() ?? false;
	}

	setIsMenu(value: boolean) {
		this.#isMenu.setValue(value);
	}

	getIsMenu(): boolean {
		return this.#isMenu.getValue() ?? false;
	}

	/**
	 * Sets whether opening an item takes the user into it.
	 * @param {boolean} value - True when the host acts on `UmbTreeItemOpenEvent`.
	 * @memberof UmbDefaultTreeContext
	 */
	setDrillable(value: boolean) {
		this.#drillable.setValue(value);
	}

	/**
	 * Returns whether opening an item takes the user into it.
	 * @returns {boolean} True when the host acts on `UmbTreeItemOpenEvent`.
	 * @memberof UmbDefaultTreeContext
	 */
	getDrillable(): boolean {
		return this.#drillable.getValue();
	}

	/**
	 * Sets the hideTreeRoot config
	 * @param {boolean} hideTreeRoot - Whether to hide the tree root
	 * @memberof UmbDefaultTreeContext
	 */
	setHideTreeRoot(hideTreeRoot: boolean) {
		if (this.getHideTreeRoot() === hideTreeRoot) return;
		this.#hideTreeRoot.setValue(hideTreeRoot);
		// we need to reset the tree if this config changes
		this.#clearTree();
		this.loadTree();
	}

	/**
	 * Gets the hideTreeRoot config
	 * @returns {boolean} - Whether the tree root is hidden
	 * @memberof UmbDefaultTreeContext
	 */
	getHideTreeRoot(): boolean {
		return this.#hideTreeRoot.getValue();
	}

	/**
	 * Sets the startNode config
	 * @param {UmbTreeStartNode} startNode - The start node
	 * @memberof UmbDefaultTreeContext
	 */
	setStartNode(startNode: UmbTreeStartNode | undefined) {
		const current = this.getStartNode();
		if (current?.unique === startNode?.unique && current?.entityType === startNode?.entityType) return;

		this.#treeItemChildrenManager.setStartNode(startNode);
		if (startNode) {
			this.#entityContext.setEntityType(startNode.entityType);
			this.#entityContext.setUnique(startNode.unique);
		}
		// we need to reset the tree if this config changes
		this.#clearTree();
		this.loadTree();
	}

	/**
	 * Gets the startNode config
	 * @returns {UmbTreeStartNode} - The start node
	 * @memberof UmbDefaultTreeContext
	 */
	getStartNode(): UmbTreeStartNode | undefined {
		return this.#treeItemChildrenManager.getStartNode();
	}

	/**
	 * Sets the startNodes config. Only two or more nodes make the tree present the nodes themselves as its top
	 * level. The single start node is configured separately, through `setStartNode`.
	 * @param {Array<UmbTreeStartNode> | undefined} startNodes - The start nodes
	 * @memberof UmbDefaultTreeContext
	 */
	setStartNodes(startNodes: Array<UmbTreeStartNode> | undefined) {
		const current = this.getStartNodes();
		const next = startNodes ?? [];
		const isUnchanged =
			current.length === next.length &&
			current.every(
				(startNode, index) =>
					startNode.unique === next[index].unique && startNode.entityType === next[index].entityType,
			);
		if (isUnchanged) return;

		this.#treeItemChildrenManager.setStartNodes(next);
		this.#clearTree();
		this.loadTree();
	}

	/**
	 * Gets the startNodes config
	 * @returns {Array<UmbTreeStartNode>} - The start nodes
	 * @memberof UmbDefaultTreeContext
	 */
	getStartNodes(): Array<UmbTreeStartNode> {
		return this.#treeItemChildrenManager.getStartNodes();
	}

	/**
	 * Sets the foldersOnly config
	 * @param {boolean} foldersOnly - Whether to show only folders
	 * @memberof UmbDefaultTreeContext
	 */
	setFoldersOnly(foldersOnly: boolean) {
		if (this.getFoldersOnly() === foldersOnly) return;
		this.#treeItemChildrenManager.setFoldersOnly(foldersOnly);
		// we need to reset the tree if this config changes
		this.#clearTree();
		this.loadTree();
	}

	/**
	 * Gets the foldersOnly config
	 * @returns {boolean} - Whether to show only folders
	 * @memberof UmbDefaultTreeContext
	 */
	getFoldersOnly(): boolean {
		return this.#treeItemChildrenManager.getFoldersOnly();
	}

	/**
	 * Updates the requestArgs config and reloads the tree.
	 * @param {Partial<RequestArgsType>} args - The request args to merge in
	 */
	public updateAdditionalRequestArgs(args: Partial<RequestArgsType>) {
		this.#treeItemChildrenManager.setAdditionalRequestArgs(args);
		this.#clearTree();
		this.loadTree();
	}

	public getAdditionalRequestArgs() {
		return this.#treeItemChildrenManager.getAdditionalRequestArgs();
	}

	/**
	 * Sets the expansion state
	 * @param {UmbTreeExpansionModel} data - The expansion state
	 * @returns {void}
	 * @memberof UmbDefaultTreeContext
	 */
	setExpansion(data: UmbTreeExpansionModel): void {
		this.expansion.setExpansion(data);
	}

	/**
	 * Gets the expansion state
	 * @returns {UmbTreeExpansionModel} - The expansion state
	 * @memberof UmbDefaultTreeContext
	 */
	getExpansion(): UmbTreeExpansionModel {
		return this.expansion.getExpansion();
	}

	/**
	 * Sets the expandTreeRoot config
	 * @param {boolean} expandTreeRoot - Whether to expand the tree root
	 * @memberof UmbDefaultTreeContext
	 */
	setExpandTreeRoot(expandTreeRoot: boolean) {
		this.#expandTreeRoot.setValue(expandTreeRoot);
		this.#toggleTreeRootExpansion(expandTreeRoot);
	}

	/**
	 * Gets the expandTreeRoot config
	 * @returns {boolean | undefined} - Whether to expand the tree root
	 * @memberof UmbDefaultTreeContext
	 */
	getExpandTreeRoot(): boolean | undefined {
		return this.#expandTreeRoot.getValue();
	}

	#toggleTreeRootExpansion(expand: boolean) {
		const treeRoot = this.#treeRoot.getValue();
		if (!treeRoot) return;
		const treeRootEntity = { entityType: treeRoot.entityType, unique: treeRoot.unique };

		if (expand) {
			this.expansion.expandItem(treeRootEntity);
		} else {
			this.expansion.collapseItem(treeRootEntity);
		}
	}

	#clearTree() {
		this.#treeRoot.setValue(undefined);
		this.#treeItemChildrenManager.clear();
	}

	#observeRepository(repositoryAlias?: string) {
		if (!repositoryAlias) throw new Error('Tree must have a repository alias.');

		new UmbExtensionApiInitializer<ManifestRepository<UmbTreeRepository<TreeItemType>>>(
			this,
			umbExtensionsRegistry,
			repositoryAlias,
			[this],
			(permitted, ctrl) => {
				this.#repository = permitted ? ctrl.api : undefined;
				this.#checkIfInitialized();
			},
		);
	}

	public override destroy(): void {
		this.loadTree.cancel();
		this.reloadTree.cancel();
		super.destroy();
	}
}

export { UmbDefaultTreeContext as api };
