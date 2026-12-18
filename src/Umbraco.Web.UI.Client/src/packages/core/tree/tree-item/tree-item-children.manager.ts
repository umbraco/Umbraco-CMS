import type { UmbTreeRootItemsRequestArgs } from '../data/index.js';
import type { UmbTreeItemModel, UmbTreeRootModel, UmbTreeStartNode } from '../types.js';
import { UmbTreeItemsNotSupportedError } from '../data/tree-items-not-supported.error.js';
import { UMB_TREE_CONTEXT } from '../tree.context.token.js';
import { UmbRequestReloadTreeItemChildrenEvent } from '../entity-actions/reload-tree-item-children/index.js';
import { UMB_TREE_ITEM_EXPANDABLE_CONTEXT } from './tree-item.context.token.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbArrayState, UmbBasicState, UmbBooleanState, UmbObjectState } from '@umbraco-cms/backoffice/observable-api';
import { UmbCancelError } from '@umbraco-cms/backoffice/resources';
import {
	UmbPaginationManager,
	UmbTargetPaginationManager,
	type UmbOffsetPaginationRequestModel,
	type UmbTargetPaginationRequestModel,
} from '@umbraco-cms/backoffice/utils';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';
import { UMB_ACTION_EVENT_CONTEXT } from '@umbraco-cms/backoffice/action';
import type { UmbEntityActionEvent } from '@umbraco-cms/backoffice/entity-action';
import {
	UmbHasChildrenEntityContext,
	UmbRequestReloadChildrenOfEntityEvent,
	UmbRequestReloadStructureForEntityEvent,
} from '@umbraco-cms/backoffice/entity-action';
import { UMB_NOTIFICATION_CONTEXT } from '@umbraco-cms/backoffice/notification';

type ResetReason = 'error' | 'empty' | 'fallback';

export class UmbTreeItemChildrenManager<
	TreeItemType extends UmbTreeItemModel = UmbTreeItemModel,
	TreeRootType extends UmbTreeRootModel = UmbTreeRootModel,
	RequestArgsType extends UmbTreeRootItemsRequestArgs = UmbTreeRootItemsRequestArgs,
> extends UmbControllerBase {
	public readonly offsetPagination = new UmbPaginationManager();
	public readonly targetPagination = new UmbTargetPaginationManager(this);

	#children = new UmbArrayState<TreeItemType>([], (x) => x.unique);
	public readonly children = this.#children.asObservable();

	#currentPageChildren = new UmbArrayState<TreeItemType>([], (x) => x.unique);
	public readonly currentPageChildren = this.#currentPageChildren.asObservable();

	#hasChildren = new UmbBooleanState(false);
	public readonly hasChildren = this.#hasChildren.asObservable();
	#hasChildrenContext = new UmbHasChildrenEntityContext(this);

	#treeItem = new UmbObjectState<TreeItemType | TreeRootType | undefined>(undefined);
	public readonly treeItem = this.#treeItem.asObservable();

	#foldersOnly = new UmbBooleanState(false);
	public readonly foldersOnly = this.#foldersOnly.asObservable();

	#additionalRequestArgs = new UmbObjectState<Partial<RequestArgsType> | object>({});
	public readonly additionalRequestArgs = this.#additionalRequestArgs.asObservable();

	#startNode = new UmbObjectState<UmbTreeStartNode | undefined>(undefined);
	public readonly startNode = this.#startNode.asObservable();

	#startNodes = new UmbArrayState<UmbTreeStartNode>([], (x) => x.unique);
	public readonly startNodes = this.#startNodes.asObservable();

	#isLoading = new UmbBooleanState(false);
	public readonly isLoading = this.#isLoading.asObservable();

	#error = new UmbBasicState<Error | undefined>(undefined);
	/**
	 * The error of the latest request for the children, or `undefined` when it succeeded. A cancelled request is not an error.
	 */
	public readonly error = this.#error.asObservable();

	#isLoadingPrevChildren = new UmbBooleanState(false);
	public readonly isLoadingPrevChildren = this.#isLoadingPrevChildren.asObservable();

	#isLoadingNextChildren = new UmbBooleanState(false);
	public readonly isLoadingNextChildren = this.#isLoadingNextChildren.asObservable();

	#takeSize: number = 100;
	#takeBeforeTarget?: number;
	#takeAfterTarget?: number;

	#actionEventContext?: typeof UMB_ACTION_EVENT_CONTEXT.TYPE;

	#treeContext?: typeof UMB_TREE_CONTEXT.TYPE;
	#parentTreeItemContext?: typeof UMB_TREE_ITEM_EXPANDABLE_CONTEXT.TYPE;
	#requestMaxRetries = 2;
	#startNodeItemsNotSupported = false;

	constructor(host: UmbControllerHost) {
		super(host);
		this.#listenForActionEvents();

		this.consumeContext(UMB_TREE_CONTEXT, (treeContext) => {
			this.#treeContext = treeContext;
		});

		this.consumeContext(UMB_TREE_ITEM_EXPANDABLE_CONTEXT, (instance) => {
			this.#parentTreeItemContext = instance;
		}).skipHost();
	}

	public setTakeSize(size: number): void {
		this.#takeSize = size;
		this.offsetPagination.setPageSize(size);
		this.targetPagination.setTakeSize(size);
	}

	/**
	 * Sets a window of items to load around the target. While a window is set, children are only loaded around a
	 * target, so without one no children are loaded.
	 * @param {number | undefined} before - The number of items to load before the target
	 * @param {number | undefined} after - The number of items to load after the target
	 */
	public setTargetTakeSize(before: number | undefined, after: number | undefined): void {
		this.#takeBeforeTarget = before;
		this.#takeAfterTarget = after;
	}

	public getTakeSize(): number {
		return this.#takeSize;
	}

	public setFoldersOnly(foldersOnly: boolean) {
		this.#foldersOnly.setValue(foldersOnly);
	}

	public getFoldersOnly() {
		return this.#foldersOnly.getValue();
	}

	/**
	 * Set the parent for which to load children.
	 * @param {(TreeItemType | TreeRootType | undefined)} treeItem - The tree item model
	 * @memberof UmbTreeItemChildrenManager
	 */
	public setTreeItem(treeItem: TreeItemType | TreeRootType | undefined) {
		this.#treeItem.setValue(treeItem);
		this.setHasChildren(treeItem?.hasChildren || false);
	}

	/**
	 * Gets the tree item for which to load children.
	 * @returns {TreeItemType | TreeRootType | undefined} - The tree item for the children
	 * @memberof UmbTreeItemChildrenManager
	 */
	public getTreeItem(): TreeItemType | TreeRootType | undefined {
		return this.#treeItem.getValue();
	}

	/**
	 * Sets additional request arguments that will be passed with the request.
	 * @param {Partial<RequestArgsType>} args - The additional request arguments
	 * @memberof UmbTreeItemChildrenManager
	 */
	public setAdditionalRequestArgs(args: Partial<RequestArgsType>) {
		this.#additionalRequestArgs.setValue({ ...this.#additionalRequestArgs.getValue(), ...args });
	}

	/**
	 * Gets additional request arguments that will be passed with the request.
	 * @returns {Partial<RequestArgsType> | undefined} - The additional request arguments.
	 * @memberof UmbTreeItemChildrenManager
	 */
	public getAdditionalRequestArgs(): Partial<RequestArgsType> | undefined {
		return this.#additionalRequestArgs.getValue();
	}

	/**
	 * Sets the startNode config
	 * @param {(UmbTreeStartNode | undefined)} startNode - The start node
	 * @memberof UmbTreeItemChildrenManager
	 */
	public setStartNode(startNode: UmbTreeStartNode | undefined) {
		this.#startNode.setValue(startNode);
	}

	/**
	 * Gets the startNode config
	 * @returns {(UmbTreeStartNode | undefined)} - The start node
	 * @memberof UmbTreeItemChildrenManager
	 */
	public getStartNode(): UmbTreeStartNode | undefined {
		return this.#startNode.getValue();
	}

	/**
	 * Sets the startNodes config. When more than one start node is given, the start nodes themselves become
	 * the children of this manager, so each of them can be expanded on its own.
	 * @param {(Array<UmbTreeStartNode> | undefined)} startNodes - The start nodes
	 * @memberof UmbTreeItemChildrenManager
	 */
	public setStartNodes(startNodes: Array<UmbTreeStartNode> | undefined) {
		this.#startNodes.setValue(startNodes ?? []);
	}

	/**
	 * Gets the startNodes config
	 * @returns {Array<UmbTreeStartNode>} - The start nodes
	 * @memberof UmbTreeItemChildrenManager
	 */
	public getStartNodes(): Array<UmbTreeStartNode> {
		return this.#startNodes.getValue();
	}

	/**
	 * Sets the hasChildren state
	 * @param {boolean} hasChildren - Whether the current tree item has children
	 * @memberof UmbTreeItemChildrenManager
	 */
	public setHasChildren(hasChildren: boolean) {
		this.#hasChildren.setValue(hasChildren);
		this.#hasChildrenContext.setHasChildren(hasChildren);
	}

	/**
	 * Gets the hasChildren state
	 * @returns {boolean} - True if the current tree item has children
	 * @memberof UmbTreeItemChildrenManager
	 */
	public getHasChildren(): boolean {
		return this.#hasChildren.getValue();
	}

	/**
	 * Loads the children for the current parent.
	 * @returns {Promise<void>}
	 * @memberof UmbTreeItemChildrenManager
	 */
	public async loadChildren(): Promise<void> {
		const target = this.targetPagination.getBaseTarget();
		/* If a new target is set we only want to reload children if the new target isn’t among the already loaded items. */
		if (target && this.isChildLoaded(target)) {
			return;
		}

		return this.#loadChildren();
	}

	/**
	 * Reloads the children for the current parent.
	 * @returns {Promise<void>}
	 * @memberof UmbTreeItemChildrenManager
	 */
	public async reloadChildren(): Promise<void> {
		this.#loadChildren(true);
	}

	public async loadPrevChildren(): Promise<void> {
		return this.#loadPrevItemsFromTarget();
	}

	public async loadNextChildren(): Promise<void> {
		return this.#loadNextItemsFromTarget();
	}

	/**
	 * Resolves the parent to load children for. With multiple start nodes the start nodes are the children, so
	 * this is only consulted when they cannot be resolved as items, in which case the first one is used — which
	 * is the behaviour of a tree that only understands a single start node.
	 * @returns {TreeItemType | TreeRootType | UmbTreeStartNode | undefined} The parent to load children for
	 */
	#getParent(): TreeItemType | TreeRootType | UmbTreeStartNode | undefined {
		return this.getStartNode() ?? this.getStartNodes()[0] ?? this.getTreeItem();
	}

	/**
	 * Whether the start nodes themselves should be loaded as the children of this manager. Only ever true for the
	 * manager owned by the tree, never for the one owned by a tree item, and only while the tree repository can
	 * resolve items by unique — a repository can only report that it cannot once it has been asked.
	 * @returns {boolean} Whether the start nodes are the children of this manager
	 */
	#loadsStartNodesAsChildren(): boolean {
		if (this.#startNodeItemsNotSupported) return false;
		if (this.getStartNodes().length < 2) return false;
		return this.#treeContext?.getRepository()?.requestTreeItems !== undefined;
	}

	#loadChildrenRetries = 0;
	async #loadChildren(reload = false): Promise<void> {
		if (this.#loadsStartNodesAsChildren()) {
			return this.#loadStartNodesAsChildren(reload);
		}

		if (this.#loadChildrenRetries > this.#requestMaxRetries) {
			this.#loadChildrenRetries = 0;
			this.#resetChildren('error');
			return;
		}

		const repository = this.#treeContext?.getRepository();
		if (!repository) throw new Error('Could not request children, repository is missing');

		const baseTarget = this.targetPagination.getBaseTarget();
		const hasCustomTargetWindow = this.#takeBeforeTarget !== undefined || this.#takeAfterTarget !== undefined;

		if (hasCustomTargetWindow && !baseTarget?.unique) {
			this.clear();
			return;
		}

		this.#isLoading.setValue(true);

		const parent = this.#getParent();
		const foldersOnly = this.getFoldersOnly();
		const additionalArgs = this.getAdditionalRequestArgs();

		// When reloading we only want to send the target values with the request if we can find the target to reload from.
		// A custom target window does not depend on the loaded items, so it can always be sent.
		const hasBaseTargetInCurrentItems = this.targetPagination.hasBaseTargetInCurrentItems();
		const canSendTarget = reload === false || hasCustomTargetWindow || hasBaseTargetInCurrentItems;

		// If all known items fit within a single page, skip target pagination and load from
		// the start instead, this prevents "show more" appearing on small lists after operations
		// that change item order like sort children.
		const totalKnownItems = this.offsetPagination.getTotalItems();
		const fitsInSinglePage =
			!hasCustomTargetWindow && reload && totalKnownItems > 0 && totalKnownItems <= this.offsetPagination.getPageSize();

		const targetPaging: UmbTargetPaginationRequestModel | undefined =
			!fitsInSinglePage && baseTarget && baseTarget.unique && canSendTarget
				? {
						target: {
							unique: baseTarget.unique,
							entityType: baseTarget.entityType,
						},
						/* When we load from a target we want to load a few items before the target so the target isn't the first item in the list
						 Currently we use 5, but this could be anything that feels "right".
						 When reloading from target when want to retrieve the same number of items that a currently loaded
						*/
						takeBefore:
							reload && hasBaseTargetInCurrentItems
								? this.targetPagination.getNumberOfCurrentItemsBeforeBaseTarget()
								: this.#takeBeforeTarget !== undefined
									? this.#takeBeforeTarget
									: this.targetPagination.getTakeSize(),
						takeAfter:
							reload && hasBaseTargetInCurrentItems
								? this.targetPagination.getNumberOfCurrentItemsAfterBaseTarget()
								: this.#takeAfterTarget !== undefined
									? this.#takeAfterTarget
									: this.targetPagination.getTakeSize(),
					}
				: undefined;

		const offsetPaging: UmbOffsetPaginationRequestModel = {
			// when reloading we want to get everything from the start
			skip: reload ? 0 : this.offsetPagination.getSkip(),
			take: reload
				? this.offsetPagination.getCurrentPageNumber() * this.offsetPagination.getPageSize()
				: this.offsetPagination.getPageSize(),
		};

		const { data, error } = parent?.unique
			? await repository.requestTreeItemsOf({
					parent: {
						unique: parent.unique,
						entityType: parent.entityType,
					},
					skip: offsetPaging.skip, // including this for backward compatibility
					take: offsetPaging.take, // including this for backward compatibility
					paging: targetPaging || offsetPaging,
					foldersOnly,
					...additionalArgs,
				})
			: await repository.requestTreeRootItems({
					skip: offsetPaging.skip, // including this for backward compatibility
					take: offsetPaging.take, // including this for backward compatibility
					paging: targetPaging || offsetPaging,
					foldersOnly,
					...additionalArgs,
				});

		// We have used a baseTarget that no longer exists on the sever. We need to retry with a new target
		if (error && error.message.includes('not found')) {
			this.#loadChildrenRetries++;
			const newBaseTarget = this.targetPagination.getNewBaseTarget();
			this.targetPagination.removeFromCurrentItems(baseTarget!);

			if (newBaseTarget) {
				this.targetPagination.setBaseTarget(newBaseTarget);
				this.#loadChildren();
			} else {
				/*
					If we can't find a new base target we reload the children from the top.
					We cancel the base target and load using skip/take pagination instead.
					This can happen if deep linked to a non existing item or all retries have failed.
				*/
				this.#resetChildren(this.#children.getValue().length === 0 ? 'empty' : 'fallback');
			}
		} else {
			this.#setError(error);
		}

		if (data) {
			const items = data.items as Array<TreeItemType>;
			this.#children.setValue(items);
			this.#currentPageChildren.setValue(items);
			this.setHasChildren(data.total > 0);

			this.offsetPagination.setTotalItems(data.total);

			this.targetPagination.setCurrentItems(items);
			this.targetPagination.setTotalItems(data.total);
			this.targetPagination.setTotalItemsBeforeStartTarget(data.totalBefore);
			this.targetPagination.setTotalItemsAfterEndTarget(data.totalAfter);

			this.#loadChildrenRetries = 0;
		}

		this.#isLoading.setValue(false);
	}

	#setError(error: Error | undefined) {
		this.#error.setValue(UmbCancelError.isUmbCancelError(error) ? undefined : error);
	}

	/**
	 * Loads the start nodes as the children of this manager. The start nodes are already known, so they are
	 * paginated client side and only the current window is resolved into items.
	 * @param {boolean} reload - Whether to start over from the first page instead of continuing from the current offset
	 * @returns {Promise<void>} Resolves once the current window of start nodes has been loaded
	 */
	async #loadStartNodesAsChildren(reload = false): Promise<void> {
		const repository = this.#treeContext?.getRepository();
		if (!repository?.requestTreeItems) throw new Error('Could not request start nodes, repository is missing');

		this.#isLoading.setValue(true);

		const uniques = this.getStartNodes().map((startNode) => startNode.unique);
		const skip = reload ? 0 : this.offsetPagination.getSkip();
		const take = reload
			? this.offsetPagination.getCurrentPageNumber() * this.offsetPagination.getPageSize()
			: this.offsetPagination.getPageSize();

		const { data, error } = await repository.requestTreeItems({
			...this.getAdditionalRequestArgs(),
			uniques: uniques.slice(skip, skip + take),
		});

		if (UmbTreeItemsNotSupportedError.isUmbTreeItemsNotSupportedError(error)) {
			// The repository cannot resolve the start nodes as items, so fall back to the children of the first of
			// them — the behaviour of a tree that only understands a single start node.
			this.#startNodeItemsNotSupported = true;
			return this.#loadChildren(reload);
		}

		this.#setError(error);

		if (error) {
			this.#isLoading.setValue(false);
			return this.#peekLoadingFailedNotification();
		}

		if (data) {
			const items = data as Array<TreeItemType>;
			this.#children.setValue(items);
			this.#currentPageChildren.setValue(items);
			this.setHasChildren(uniques.length > 0);

			this.offsetPagination.setTotalItems(uniques.length);

			this.targetPagination.setCurrentItems(items);
			this.targetPagination.setTotalItems(uniques.length);
			this.targetPagination.setTotalItemsBeforeStartTarget(0);
			this.targetPagination.setTotalItemsAfterEndTarget(undefined);
		}

		this.#isLoading.setValue(false);
	}

	async #loadNextStartNodesAsChildren() {
		const repository = this.#treeContext?.getRepository();
		if (!repository?.requestTreeItems) throw new Error('Could not request start nodes, repository is missing');

		this.#isLoading.setValue(true);
		this.#isLoadingNextChildren.setValue(true);

		const uniques = this.getStartNodes().map((startNode) => startNode.unique);
		const skip = this.#children.getValue().length;

		const { data, error } = await repository.requestTreeItems({
			...this.getAdditionalRequestArgs(),
			uniques: uniques.slice(skip, skip + this.offsetPagination.getPageSize()),
		});

		if (error) {
			this.#isLoading.setValue(false);
			this.#isLoadingNextChildren.setValue(false);
			return this.#peekLoadingFailedNotification();
		}

		if (data) {
			const items = data as Array<TreeItemType>;
			this.#children.append(items);
			this.#currentPageChildren.setValue(items);

			this.offsetPagination.setCurrentPageNumber(this.offsetPagination.getCurrentPageNumber() + 1);

			this.targetPagination.appendCurrentItems(items);
			this.targetPagination.setTotalItemsAfterEndTarget(undefined);
		}

		this.#isLoading.setValue(false);
		this.#isLoadingNextChildren.setValue(false);
	}

	#loadPrevItemsRetries = 0;
	async #loadPrevItemsFromTarget() {
		// There is nothing above the start nodes to load.
		if (this.#loadsStartNodesAsChildren()) return;

		if (this.#loadPrevItemsRetries > this.#requestMaxRetries) {
			// If we have exceeded the maximum number of retries, we need to reset the base target and load from the top
			this.#loadPrevItemsRetries = 0;
			this.#resetChildren('error');
			return;
		}

		const repository = this.#treeContext?.getRepository();
		if (!repository) throw new Error('Could not request children, repository is missing');

		this.#isLoading.setValue(true);
		this.#isLoadingPrevChildren.setValue(true);

		const parent = this.#getParent();
		const foldersOnly = this.getFoldersOnly();
		const additionalArgs = this.getAdditionalRequestArgs();
		const startTarget = this.targetPagination.getStartTarget();

		const targetPaging: UmbTargetPaginationRequestModel | undefined = {
			target: startTarget,
			takeBefore: this.targetPagination.getTakeSize(),
			takeAfter: 0,
		};

		const { data, error } = parent?.unique
			? await repository.requestTreeItemsOf({
					parent: {
						unique: parent.unique,
						entityType: parent.entityType,
					},
					paging: targetPaging,
					foldersOnly,
					...additionalArgs,
				})
			: await repository.requestTreeRootItems({
					paging: targetPaging,
					foldersOnly,
					...additionalArgs,
				});

		if (error && error.message.includes('not found')) {
			this.#loadPrevItemsRetries++;
			const newStartTarget = this.targetPagination.getNewStartTarget();
			this.targetPagination.removeFromCurrentItems(startTarget);

			if (newStartTarget) {
				this.#loadPrevItemsFromTarget();
			} else {
				/*
					If we can't find a new end target we reload the children from the top.
					We cancel the base target and load using skip/take pagination instead.
				*/
				this.#resetChildren(this.#children.getValue().length === 0 ? 'empty' : 'fallback');
			}
		}

		if (data) {
			if (data.totalBefore === undefined) {
				throw new Error('totalBefore is missing in the response');
			}

			const items = data.items as Array<TreeItemType>;

			// We have loaded previous items so we add them to the top of the array
			const reversedItems = [...items].reverse();
			this.#children.prepend(reversedItems);

			this.setHasChildren(data.total > 0);

			this.targetPagination.prependCurrentItems(reversedItems);
			this.targetPagination.setTotalItems(data.total);
			this.targetPagination.setTotalItemsBeforeStartTarget(data.totalBefore);
		}

		this.#isLoading.setValue(false);
		this.#isLoadingPrevChildren.setValue(false);
	}

	#loadNextItemsRetries = 0;
	async #loadNextItemsFromTarget() {
		if (this.#loadsStartNodesAsChildren()) {
			return this.#loadNextStartNodesAsChildren();
		}

		if (this.#loadNextItemsRetries > this.#requestMaxRetries) {
			// If we have exceeded the maximum number of retries, we need to reset the base target and load from the top
			this.#loadNextItemsRetries = 0;
			this.#resetChildren('error');
			return;
		}

		const repository = this.#treeContext?.getRepository();
		if (!repository) throw new Error('Could not request children, repository is missing');

		this.#isLoading.setValue(true);
		this.#isLoadingNextChildren.setValue(true);

		const parent = this.#getParent();
		const foldersOnly = this.getFoldersOnly();
		const additionalArgs = this.getAdditionalRequestArgs();
		const endTarget = this.targetPagination.getEndTarget();

		const targetPaging: UmbTargetPaginationRequestModel | undefined = {
			target: endTarget,
			takeBefore: 0,
			takeAfter: this.targetPagination.getTakeSize(),
		};

		const offsetPaging: UmbOffsetPaginationRequestModel = {
			// Derive skip from the already-loaded children rather than the page counter: the page number
			// is only advanced after this request completes, so reading it here would trail by one page.
			skip: this.#children.getValue().length,
			take: this.offsetPagination.getPageSize(),
		};

		const { data, error } = parent?.unique
			? await repository.requestTreeItemsOf({
					parent: {
						unique: parent.unique,
						entityType: parent.entityType,
					},
					skip: offsetPaging.skip, // including this for backward compatibility
					take: offsetPaging.take, // including this for backward compatibility
					paging: targetPaging,
					foldersOnly,
					...additionalArgs,
				})
			: await repository.requestTreeRootItems({
					skip: offsetPaging.skip, // including this for backward compatibility
					take: offsetPaging.take, // including this for backward compatibility
					paging: targetPaging,
					foldersOnly,
					...additionalArgs,
				});

		if (error && error.message.includes('not found')) {
			this.#loadNextItemsRetries++;
			const newEndTarget = this.targetPagination.getNewEndTarget();
			this.targetPagination.removeFromCurrentItems(endTarget);

			if (newEndTarget) {
				this.#loadNextItemsFromTarget();
			} else {
				/*
					If we can't find a new end target we reload the children from the top.
					We cancel the base target and load using skip/take pagination instead.
				*/
				this.#resetChildren(this.#children.getValue().length === 0 ? 'empty' : 'fallback');
			}
		}

		if (data) {
			const items = data.items as Array<TreeItemType>;
			this.#children.append(items);
			this.#currentPageChildren.setValue(items);
			this.setHasChildren(data.total > 0);

			this.offsetPagination.setTotalItems(data.total);
			this.offsetPagination.setCurrentPageNumber(this.offsetPagination.getCurrentPageNumber() + 1);

			this.targetPagination.appendCurrentItems(data.items);
			this.targetPagination.setTotalItems(data.total);
			this.targetPagination.setTotalItemsAfterEndTarget(data.totalAfter);

			this.#loadNextItemsRetries = 0;
		}

		this.#isLoading.setValue(false);
		this.#isLoadingNextChildren.setValue(false);
	}

	/**
	 * Checks if a specific child is loaded
	 * @param {(UmbEntityModel | undefined)} entity - The entity to check
	 * @returns {boolean} - True if items has been loaded
	 * @memberof UmbTreeItemChildrenManager
	 */
	public isChildLoaded(entity: UmbEntityModel | undefined): boolean {
		return this.#children
			.getValue()
			.some((child) => child.entityType === entity?.entityType && entity.unique === child.unique);
	}

	/**
	 * Checks if any children have been loaded
	 * @returns {boolean} - True if any items has been loaded
	 * @memberof UmbTreeItemChildrenManager
	 */
	public hasLoadedChildren(): boolean {
		return this.#children.getValue().length > 0;
	}

	/**
	 * Clears the internal state
	 * @memberof UmbTreeItemChildrenManager
	 */
	public clear(): void {
		this.#children.setValue([]);
		this.#currentPageChildren.setValue([]);
		this.offsetPagination.clear();
		this.targetPagination.clear();
	}

	/**
	 * Loads children using offset pagination only.
	 * This is a "safe" fallback that does NOT:
	 * - Use target pagination
	 * - Retry with new targets
	 * - Call #resetChildren (preventing recursion)
	 * - Throw errors (fails gracefully)
	 */
	async #loadChildrenWithOffsetPagination(): Promise<void> {
		if (this.#loadsStartNodesAsChildren()) {
			return this.#loadStartNodesAsChildren(true);
		}

		const repository = this.#treeContext?.getRepository();
		if (!repository) {
			// Terminal fallback - fail silently rather than throwing
			return;
		}

		this.#isLoading.setValue(true);

		const parent = this.#getParent();
		const foldersOnly = this.getFoldersOnly();
		const additionalArgs = this.getAdditionalRequestArgs();

		const offsetPaging: UmbOffsetPaginationRequestModel = {
			skip: 0, // Always from the start
			take: this.offsetPagination.getPageSize(),
		};

		const { data, error } = parent?.unique
			? await repository.requestTreeItemsOf({
					parent: { unique: parent.unique, entityType: parent.entityType },
					skip: offsetPaging.skip,
					take: offsetPaging.take,
					paging: offsetPaging,
					foldersOnly,
					...additionalArgs,
				})
			: await repository.requestTreeRootItems({
					skip: offsetPaging.skip,
					take: offsetPaging.take,
					paging: offsetPaging,
					foldersOnly,
					...additionalArgs,
				});

		this.#setError(error);

		if (data) {
			const items = data.items as Array<TreeItemType>;
			this.#children.setValue(items);
			this.setHasChildren(data.total > 0);
			this.offsetPagination.setTotalItems(data.total);
		}
		// Note: On error, we simply don't update state - UI shows stale data
		// This is the terminal fallback, no further recovery

		this.#isLoading.setValue(false);
	}

	async #peekLoadingFailedNotification(): Promise<void> {
		const notificationManager = await this.getContext(UMB_NOTIFICATION_CONTEXT);
		notificationManager?.peek('danger', { data: { message: 'Menu loading failed.' } });
	}

	async #resetChildren(reason: ResetReason = 'error'): Promise<void> {
		// Clear pagination state
		this.targetPagination.clear();
		this.offsetPagination.clear();

		// Reset retry counters to prevent any lingering retry state
		this.#loadChildrenRetries = 0;
		this.#loadPrevItemsRetries = 0;
		this.#loadNextItemsRetries = 0;

		// Load using offset pagination only - this is our terminal fallback
		await this.#loadChildrenWithOffsetPagination();

		// Only show notification for actual errors
		if (reason === 'error') {
			const notificationManager = await this.getContext(UMB_NOTIFICATION_CONTEXT);
			notificationManager?.peek('danger', {
				data: { message: 'Menu loading failed. Showing the first items again.' },
			});
		}
	}

	public async loadPage(pageNumber: number): Promise<void> {
		this.offsetPagination.setCurrentPageNumber(pageNumber);
		this.#children.setValue([]);
		await this.#loadChildren();
	}

	#listenForActionEvents() {
		this.consumeContext(UMB_ACTION_EVENT_CONTEXT, (instance) => {
			this.#removeEventListeners();
			this.#actionEventContext = instance;

			this.#actionEventContext?.addEventListener(
				UmbRequestReloadTreeItemChildrenEvent.TYPE,
				this.#onReloadChildrenRequest as EventListener,
			);

			this.#actionEventContext?.addEventListener(
				UmbRequestReloadChildrenOfEntityEvent.TYPE,
				this.#onReloadChildrenRequest as EventListener,
			);

			this.#actionEventContext?.addEventListener(
				UmbRequestReloadStructureForEntityEvent.TYPE,
				this.#onReloadStructureForEntityRequest as unknown as EventListener,
			);
		});
	}

	#onReloadChildrenRequest = (event: UmbEntityActionEvent) => {
		// With the start nodes as our children, each of them owns its own children, so there is no
		// single parent to match against.
		if (this.#loadsStartNodesAsChildren()) return;

		// Match against the parent we actually load children for. When drilled into a start node
		// the children belong to the start node, not the tree root held by getTreeItem().
		const parent = this.#getParent();

		if (event.getEntityType() !== parent?.entityType) return;
		if (event.getUnique() !== parent?.unique) return;

		this.reloadChildren();
	};

	#onReloadStructureForEntityRequest = async (event: UmbRequestReloadStructureForEntityEvent) => {
		const entity = { entityType: event.getEntityType(), unique: event.getUnique() };

		// A child we are currently displaying changed its structure (e.g. was deleted, moved or
		// renamed). Reload our own children so the change is reflected. This is the manager that
		// owns the displayed list, so it also covers flat card/table views where the children have
		// no individual tree-item context to react on their own behalf.
		if (this.isChildLoaded(entity)) {
			this.reloadChildren();
			return;
		}

		// Our own item changed and no parent manager displays us as a child (we are the
		// root/context-level manager). Reload the whole tree so the change is picked up.
		const treeItem = this.getTreeItem();
		if (
			!this.#parentTreeItemContext &&
			event.getEntityType() === treeItem?.entityType &&
			event.getUnique() === treeItem?.unique
		) {
			this.#treeContext?.reloadTree();
		}
	};

	#removeEventListeners = () => {
		this.#actionEventContext?.removeEventListener(
			UmbRequestReloadTreeItemChildrenEvent.TYPE,
			this.#onReloadChildrenRequest as EventListener,
		);

		this.#actionEventContext?.removeEventListener(
			UmbRequestReloadChildrenOfEntityEvent.TYPE,
			this.#onReloadChildrenRequest as EventListener,
		);

		this.#actionEventContext?.removeEventListener(
			UmbRequestReloadStructureForEntityEvent.TYPE,
			this.#onReloadStructureForEntityRequest as unknown as EventListener,
		);
	};

	override destroy(): void {
		this.#removeEventListeners();
		super.destroy();
	}
}
