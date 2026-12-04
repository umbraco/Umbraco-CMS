import {
	UMB_BLOCK_VALUE_TREE_ROOT,
	umbBlockValueTreeContainerId,
	umbBlockValueTreeDescendantsOf,
	type UmbBlockValueTree,
	type UmbBlockValueTreeBlock,
	type UmbBlockValueTreeContainer,
} from './block-value-tree.function.js';
import { umbLongestCommonSubsequence } from '@umbraco-cms/backoffice/utils';

/**
 * How a block of one tree relates to the other tree. A kept or replaced block is in both trees: `before` is its
 * key in the first tree and `after` its key in the second. An added block is only in the second tree, a removed
 * block only in the first; `descendants` counts the blocks nested in it, which are not listed themselves.
 */
export type UmbBlockValueTreeChange =
	| {
			kind: 'kept' | 'replaced';
			before: string;
			after: string;
			/** The block is in another place: another container, or out of order within its container. */
			moved: boolean;
	  }
	| { kind: 'added'; after: string; descendants: number }
	| { kind: 'removed'; before: string; descendants: number };

export type UmbBlockValueTreeChangeKind = UmbBlockValueTreeChange['kind'];

export interface UmbBlockValueTreeCompareOptions {
	/**
	 * Tells how alike two blocks are, from 0 to 1, so that a block deleted and added again with a new key can be
	 * followed. Without it, such a block is reported as removed and added.
	 */
	similarity?: (before: UmbBlockValueTreeBlock, after: UmbBlockValueTreeBlock) => number;
	/** The similarity from which two blocks are taken to be the same block. Defaults to 0.8. */
	threshold?: number;
}

/** The keys of the blocks in both trees, each way: a replaced block has a key in each tree. */
interface UmbBlockKeyMaps {
	beforeKeyByAfterKey: Map<string, string>;
	afterKeyByBeforeKey: Map<string, string>;
	beforeKeyOf: (afterKey: string) => string | undefined;
	afterKeyOf: (beforeKey: string) => string | undefined;
}

/**
 * Relates the blocks of two trees, matched by key so that a block is followed wherever it moves.
 *
 * A block is moved when it changed container, or when it fell out of the longest run of blocks that kept their
 * order in its container and is not at its old position. Inserting or removing a block therefore does not move the
 * blocks after it. An added or removed block is listed once, with the blocks nested in it counted.
 * @param {UmbBlockValueTree} before - The tree the comparison starts from.
 * @param {UmbBlockValueTree} after - The tree the comparison ends at.
 * @param {UmbBlockValueTreeCompareOptions} [options] - Options.
 * @returns {Array<UmbBlockValueTreeChange>} One change per block, in the order the blocks appear, with removed
 * blocks placed after the block they followed.
 */
export function umbCompareBlockValueTrees(
	before: UmbBlockValueTree,
	after: UmbBlockValueTree,
	options: UmbBlockValueTreeCompareOptions = {},
): Array<UmbBlockValueTreeChange> {
	const keys = keyMaps(before, after, pairReplacedBlocks(before, after, options));
	const moved = findMovedBlocks(before, after, keys);
	return orderChanges(before, after, keys, moved);
}

/**
 * Pairs blocks that were deleted and added again: an added block with the removed block most like it, of the same
 * element type and in the same place. A library element is only paired with a placement of the same element.
 * @param {UmbBlockValueTree} before - The first tree.
 * @param {UmbBlockValueTree} after - The second tree.
 * @param {UmbBlockValueTreeCompareOptions} options - The similarity and its threshold.
 * @returns {Map<string, string>} The pairs, before key by after key.
 */
function pairReplacedBlocks(
	before: UmbBlockValueTree,
	after: UmbBlockValueTree,
	options: UmbBlockValueTreeCompareOptions,
): Map<string, string> {
	const beforeKeyByAfterKey = new Map<string, string>();
	const afterKeyByBeforeKey = new Map<string, string>();
	if (!options.similarity) return beforeKeyByAfterKey;
	const threshold = options.threshold ?? 0.8;
	const removed = [...before.blocks.values()].filter((x) => !after.blocks.has(x.key));
	for (const block of after.blocks.values()) {
		if (before.blocks.has(block.key)) continue;
		let best: string | undefined;
		let bestScore = 0;
		for (const candidate of removed) {
			if (afterKeyByBeforeKey.has(candidate.key) || candidate.contentTypeKey !== block.contentTypeKey) continue;
			if ((candidate.external || block.external) && candidate.contentKey !== block.contentKey) continue;
			// Parents are paired before their children, so a block in a replaced parent can still be paired.
			if (containerIdOf(before, candidate, afterKeyByBeforeKey) !== containerIdOf(after, block)) continue;
			const score = options.similarity(candidate, block);
			if (score > bestScore) {
				best = candidate.key;
				bestScore = score;
			}
		}
		if (best && bestScore >= threshold) {
			beforeKeyByAfterKey.set(block.key, best);
			afterKeyByBeforeKey.set(best, block.key);
		}
	}
	return beforeKeyByAfterKey;
}

/**
 * The keys of the blocks in both trees, each way.
 * @param {UmbBlockValueTree} before - The first tree.
 * @param {UmbBlockValueTree} after - The second tree.
 * @param {Map<string, string>} replaced - The replaced blocks, before key by after key.
 * @returns {UmbBlockKeyMaps} The keys.
 */
function keyMaps(before: UmbBlockValueTree, after: UmbBlockValueTree, replaced: Map<string, string>): UmbBlockKeyMaps {
	const afterKeyByBeforeKey = new Map([...replaced].map(([afterKey, beforeKey]) => [beforeKey, afterKey]));
	return {
		beforeKeyByAfterKey: replaced,
		afterKeyByBeforeKey,
		beforeKeyOf: (afterKey) => (before.blocks.has(afterKey) ? afterKey : replaced.get(afterKey)),
		afterKeyOf: (beforeKey) => (after.blocks.has(beforeKey) ? beforeKey : afterKeyByBeforeKey.get(beforeKey)),
	};
}

/**
 * The blocks in both trees that moved: to another container, or out of order within their container.
 * @param {UmbBlockValueTree} before - The first tree.
 * @param {UmbBlockValueTree} after - The second tree.
 * @param {UmbBlockKeyMaps} keys - The keys of the blocks in both trees.
 * @returns {Set<string>} The after keys of the moved blocks.
 */
function findMovedBlocks(before: UmbBlockValueTree, after: UmbBlockValueTree, keys: UmbBlockKeyMaps): Set<string> {
	const moved = new Set<string>();
	for (const key of after.blocks.keys()) {
		const beforeKey = keys.beforeKeyOf(key);
		if (!beforeKey) continue;
		const beforeContainer = containerIdOf(before, before.blocks.get(beforeKey)!, keys.afterKeyByBeforeKey);
		if (beforeContainer !== containerIdOf(after, after.blocks.get(key)!)) moved.add(key);
	}
	for (const container of after.containers.values()) {
		const beforeContainer = before.containers.get(containerIdIn(container, keys.beforeKeyByAfterKey));
		if (!beforeContainer) continue;
		const stayed = container.keys.filter((key) => {
			const beforeKey = keys.beforeKeyOf(key);
			return beforeKey !== undefined && beforeContainer.keys.includes(beforeKey);
		});
		const stayedBeforeKeys = stayed.map((x) => keys.beforeKeyOf(x)!);
		const kept = umbLongestCommonSubsequence(
			beforeContainer.keys.filter((key) => stayedBeforeKeys.includes(key)),
			stayedBeforeKeys,
		);
		for (const key of stayed) {
			const beforeKey = keys.beforeKeyOf(key)!;
			// A block still at the same position has not moved, though others moved around it.
			const samePosition = before.blocks.get(beforeKey)!.index === after.blocks.get(key)!.index;
			if (!kept.has(beforeKey) && !samePosition) moved.add(key);
		}
	}
	return moved;
}

/**
 * One change per block, in the order the blocks appear in the second tree, with removed blocks placed after the
 * block they followed. The blocks nested in an added or removed block are counted rather than listed.
 * @param {UmbBlockValueTree} before - The first tree.
 * @param {UmbBlockValueTree} after - The second tree.
 * @param {UmbBlockKeyMaps} keys - The keys of the blocks in both trees.
 * @param {Set<string>} moved - The after keys of the moved blocks.
 * @returns {Array<UmbBlockValueTreeChange>} The changes.
 */
function orderChanges(
	before: UmbBlockValueTree,
	after: UmbBlockValueTree,
	keys: UmbBlockKeyMaps,
	moved: Set<string>,
): Array<UmbBlockValueTreeChange> {
	const afterOrder = depthFirstOrder(after);
	const beforeSequence = [...depthFirstOrder(before).keys()];
	const beforePosition = new Map(beforeSequence.map((key, index) => [key, index]));
	const isGone = (beforeKey: string) => !keys.afterKeyOf(beforeKey);
	const isNew = (afterKey: string) => !keys.beforeKeyOf(afterKey);
	const ordered: Array<{ order: number; change: UmbBlockValueTreeChange }> = [];

	for (const key of after.blocks.keys()) {
		const beforeKey = keys.beforeKeyOf(key);
		const order = afterOrder.get(key)!;
		if (beforeKey) {
			const kind = keys.beforeKeyByAfterKey.has(key) ? 'replaced' : 'kept';
			ordered.push({ order, change: { kind, before: beforeKey, after: key, moved: moved.has(key) } });
		} else if (!hasAncestor(after, key, isNew)) {
			const descendants = umbBlockValueTreeDescendantsOf(after, key).filter(isNew).length;
			ordered.push({ order, change: { kind: 'added', after: key, descendants } });
		}
	}
	for (const key of before.blocks.keys()) {
		if (!isGone(key) || hasAncestor(before, key, isGone)) continue;
		const descendants = umbBlockValueTreeDescendantsOf(before, key).filter(isGone).length;
		ordered.push({ order: orderAfterPreceding(key), change: { kind: 'removed', before: key, descendants } });
	}
	return ordered.sort((a, b) => a.order - b.order).map((x) => x.change);

	/**
	 * Where a removed block goes in the order of the second tree: half a step after the block it followed, or
	 * before all blocks when no block it followed is left.
	 * @param {string} key - The key of the removed block.
	 * @returns {number} The order.
	 */
	function orderAfterPreceding(key: string): number {
		for (let i = beforePosition.get(key)! - 1; i >= 0; i--) {
			const afterKey = keys.afterKeyOf(beforeSequence[i]);
			if (afterKey && afterOrder.has(afterKey)) return afterOrder.get(afterKey)! + 0.5;
		}
		return -1;
	}
}

/**
 * The id of a container, with its parent named by a key of the other tree where the map has one. Containers in the
 * same place in both trees then have the same id, also when their parent was replaced.
 * @param {UmbBlockValueTreeContainer} container - The container.
 * @param {Map<string, string>} [parentKeys] - The key in the other tree of each replaced block.
 * @returns {string} The id.
 */
function containerIdIn(container: UmbBlockValueTreeContainer, parentKeys?: Map<string, string>): string {
	const parentKey = container.parentKey && (parentKeys?.get(container.parentKey) ?? container.parentKey);
	return umbBlockValueTreeContainerId({ ...container, parentKey });
}

/**
 * The id of the container of a block, as `containerIdIn` names it.
 * @param {UmbBlockValueTree} tree - The tree holding the block.
 * @param {UmbBlockValueTreeBlock} block - The block.
 * @param {Map<string, string>} [parentKeys] - The key in the other tree of each replaced block.
 * @returns {string} The id.
 */
function containerIdOf(
	tree: UmbBlockValueTree,
	block: UmbBlockValueTreeBlock,
	parentKeys?: Map<string, string>,
): string {
	return containerIdIn(tree.containers.get(block.containerId)!, parentKeys);
}

/**
 * The position of each block when the tree is read top to bottom, nested blocks after the block holding them.
 * @param {UmbBlockValueTree} tree - The tree.
 * @returns {Map<string, number>} The position of each block, by key.
 */
function depthFirstOrder(tree: UmbBlockValueTree): Map<string, number> {
	const order = new Map<string, number>();
	const walk = (container: UmbBlockValueTreeContainer | undefined) => {
		for (const key of container?.keys ?? []) {
			order.set(key, order.size);
			tree.childContainers.get(key)?.forEach(walk);
		}
	};
	walk(tree.containers.get(UMB_BLOCK_VALUE_TREE_ROOT));
	return order;
}

/**
 * Whether any block holding a block, at any depth, meets a condition.
 * @param {UmbBlockValueTree} tree - The tree.
 * @param {string} key - The key of the block.
 * @param {(ancestorKey: string) => boolean} predicate - The condition.
 * @returns {boolean} True if an ancestor meets the condition.
 */
function hasAncestor(tree: UmbBlockValueTree, key: string, predicate: (ancestorKey: string) => boolean): boolean {
	let parentKey = tree.blocks.get(key)?.parentKey;
	while (parentKey) {
		if (predicate(parentKey)) return true;
		parentKey = tree.blocks.get(parentKey)?.parentKey;
	}
	return false;
}
