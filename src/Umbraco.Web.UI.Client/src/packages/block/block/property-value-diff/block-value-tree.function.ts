import type { UmbBlockDataModel, UmbBlockLayoutBaseModel, UmbBlockValueType } from '../types.js';
import { umbParsePropertyValue } from '@umbraco-cms/backoffice/property';

export interface UmbBlockValueTreeValue {
	alias: string;
	editorAlias?: string;
	value: unknown;
	/** The container of the blocks this value holds, when it holds blocks. */
	containerId?: string;
}

export interface UmbBlockValueTreeBlock {
	/** The key of the placement: the layout key where layouts have one, else the content key. */
	key: string;
	contentKey: string;
	/** Whether the content is an element of the library, which the value refers to but does not hold. */
	external?: boolean;
	/** The element type of the content; empty for an element of the library. */
	contentTypeKey: string;
	settingsTypeKey?: string;
	containerId: string;
	parentKey?: string;
	index: number;
	/** The width of the block in grid columns, for layouts that size their blocks. */
	columnSpan?: number;
	/** The height of the block in grid rows, for layouts that size their blocks. */
	rowSpan?: number;
	values: Array<UmbBlockValueTreeValue>;
	settings: Array<UmbBlockValueTreeValue>;
}

/** Where a container is: the property itself, an area of a block, or a value of a block that holds blocks. */
export interface UmbBlockValueTreeSlot {
	/** The block holding the container; none for the property itself. */
	parentKey?: string;
	/** The area of the parent block, when the blocks are in an area. */
	areaKey?: string;
	/** The value of the parent block, when the blocks are nested in a value. */
	valueAlias?: string;
}

export interface UmbBlockValueTreeContainer extends UmbBlockValueTreeSlot {
	id: string;
	keys: Array<string>;
}

export interface UmbBlockValueTree {
	blocks: Map<string, UmbBlockValueTreeBlock>;
	containers: Map<string, UmbBlockValueTreeContainer>;
	/** The containers of each block, by block key: those of its values first, then those of its areas. */
	childContainers: Map<string, Array<UmbBlockValueTreeContainer>>;
}

const ROOT_CONTAINER_ID = 'root';

const EMPTY_GUID = '00000000-0000-0000-0000-000000000000';

/** A layout entry of any block editor, with what some editors or versions add to it. */
interface UmbBlockValueTreeLayoutEntry extends Omit<UmbBlockLayoutBaseModel, 'key'> {
	/** The key of the placement, which values saved by versions before it was introduced do not have. */
	key?: string;
	columnSpan?: number;
	rowSpan?: number;
	areas?: Array<{ key: string; items: Array<UmbBlockValueTreeLayoutEntry> }>;
}

/**
 * The id of the container in a slot. Containers of two trees in the same slot have the same id.
 * @param {UmbBlockValueTreeSlot} slot - The slot.
 * @returns {string} The id.
 */
export function umbBlockValueTreeContainerId(slot: UmbBlockValueTreeSlot): string {
	if (!slot.parentKey) return ROOT_CONTAINER_ID;
	return slot.areaKey !== undefined ? `${slot.parentKey}#${slot.areaKey}` : `${slot.parentKey}/${slot.valueAlias}`;
}

/**
 * The container of the blocks at the top level of the property.
 * @param {UmbBlockValueTree} tree - The tree.
 * @returns {UmbBlockValueTreeContainer} The container.
 */
export function umbBlockValueTreeRootOf(tree: UmbBlockValueTree): UmbBlockValueTreeContainer {
	return tree.containers.get(ROOT_CONTAINER_ID)!;
}

/**
 * Whether a value has the shape of a block value: a layout and the content of the blocks in it.
 * @param {unknown} value - The value.
 * @returns {boolean} True if the value is a block value.
 */
export function umbIsBlockValue(value: unknown): value is UmbBlockValueType {
	return (
		!!value &&
		typeof value === 'object' &&
		typeof (value as UmbBlockValueType).layout === 'object' &&
		Array.isArray((value as UmbBlockValueType).contentData)
	);
}

/**
 * The blocks placed in a rich text value, if any. A rich text value holds an empty block value when it has no
 * blocks, which counts as none.
 * @param {unknown} value - The parsed value.
 * @returns {UmbBlockValueType | undefined} The block value.
 */
export function umbRichTextBlocksOf(value: unknown): UmbBlockValueType | undefined {
	if (!value || typeof value !== 'object') return undefined;
	const blocks = (value as { blocks?: unknown }).blocks;
	if (!umbIsBlockValue(blocks)) return undefined;
	const placed = Object.values(blocks.layout ?? {}).some((entries) => Array.isArray(entries) && entries.length > 0);
	return placed ? blocks : undefined;
}

/**
 * Reads a block value, and the blocks nested in its values and areas, into one tree so that a block can be followed
 * wherever it moves. Only the values of the given culture and of the default segment are read.
 * @param {unknown} value - The block value.
 * @param {string | null} [culture] - The culture to read, or null for culture invariant values.
 * @returns {UmbBlockValueTree} The tree.
 */
export function umbBuildBlockValueTree(value: unknown, culture: string | null = null): UmbBlockValueTree {
	const tree: UmbBlockValueTree = { blocks: new Map(), containers: new Map(), childContainers: new Map() };
	const root = addContainer({});
	const parsed = umbParsePropertyValue(value);
	if (umbIsBlockValue(parsed)) readValue(parsed, root);
	return tree;

	/**
	 * Adds an empty container for a slot.
	 * @param {UmbBlockValueTreeSlot} slot - The slot.
	 * @returns {UmbBlockValueTreeContainer} The container.
	 */
	function addContainer(slot: UmbBlockValueTreeSlot): UmbBlockValueTreeContainer {
		const container: UmbBlockValueTreeContainer = { ...slot, id: umbBlockValueTreeContainerId(slot), keys: [] };
		tree.containers.set(container.id, container);
		if (slot.parentKey) {
			const siblings = tree.childContainers.get(slot.parentKey) ?? [];
			siblings.push(container);
			tree.childContainers.set(slot.parentKey, siblings);
		}
		return container;
	}

	/**
	 * Reads the blocks of a block value into a container.
	 * @param {UmbBlockValueType} blockValue - The block value.
	 * @param {UmbBlockValueTreeContainer} container - The container.
	 */
	function readValue(blockValue: UmbBlockValueType, container: UmbBlockValueTreeContainer) {
		const layout = Object.values(blockValue.layout ?? {})[0];
		const byKey = (list: Array<UmbBlockDataModel> | undefined) =>
			new Map((list ?? []).filter((x) => x?.key).map((x) => [x.key, x]));
		const entries = Array.isArray(layout) ? (layout as Array<UmbBlockValueTreeLayoutEntry>) : [];
		readEntries(entries, container, byKey(blockValue.contentData), byKey(blockValue.settingsData));
	}

	/**
	 * Reads layout entries, and the areas in them, into a container.
	 * @param {Array<UmbBlockValueTreeLayoutEntry>} entries - The layout entries.
	 * @param {UmbBlockValueTreeContainer} container - The container.
	 * @param {Map<string, UmbBlockDataModel>} content - The content of the blocks, by key.
	 * @param {Map<string, UmbBlockDataModel>} settings - The settings of the blocks, by key.
	 */
	function readEntries(
		entries: Array<UmbBlockValueTreeLayoutEntry>,
		container: UmbBlockValueTreeContainer,
		content: Map<string, UmbBlockDataModel>,
		settings: Map<string, UmbBlockDataModel>,
	) {
		for (const entry of entries) {
			if (!entry?.contentKey) continue;
			const key = placementKeyOf(entry);
			const data = content.get(entry.contentKey);
			if ((!data && entry.isExternalContent !== true) || tree.blocks.has(key)) continue;
			const settingsData = entry.settingsKey ? settings.get(entry.settingsKey) : undefined;
			const block = newBlock(entry, container, data, settingsData);
			container.keys.push(key);
			tree.blocks.set(key, block);
			block.values = data ? readBlockValues(block, data, true) : [];
			block.settings = settingsData ? readBlockValues(block, settingsData, false) : [];

			for (const area of entry.areas ?? []) {
				const areaContainer = addContainer({ parentKey: key, areaKey: area.key });
				readEntries(area.items ?? [], areaContainer, content, settings);
			}
		}
	}

	/**
	 * Reads the values of a block, and the blocks nested in them.
	 * @param {UmbBlockValueTreeBlock} block - The block.
	 * @param {UmbBlockDataModel} data - The content or settings of the block.
	 * @param {boolean} nest - Whether to read the blocks nested in the values.
	 * @returns {Array<UmbBlockValueTreeValue>} The values.
	 */
	function readBlockValues(block: UmbBlockValueTreeBlock, data: UmbBlockDataModel, nest: boolean) {
		return (data.values ?? [])
			.filter((x) => x && (!x.culture || x.culture === culture) && !x.segment)
			.map((x) => {
				const item: UmbBlockValueTreeValue = { alias: x.alias, editorAlias: x.editorAlias, value: x.value };
				const parsed = umbParsePropertyValue(x.value);
				const nested = umbIsBlockValue(parsed) ? parsed : umbRichTextBlocksOf(parsed);
				if (nest && nested) {
					const nestedContainer = addContainer({ parentKey: block.key, valueAlias: x.alias });
					item.containerId = nestedContainer.id;
					readValue(nested, nestedContainer);
				}
				return item;
			});
	}
}

/**
 * The key of a placement. A layout without placement keys, or with an empty one, knows each block by its content.
 * @param {UmbBlockValueTreeLayoutEntry} entry - The layout entry.
 * @returns {string} The key.
 */
function placementKeyOf(entry: UmbBlockValueTreeLayoutEntry): string {
	return entry.key && entry.key !== EMPTY_GUID ? entry.key : entry.contentKey;
}

/**
 * A block of the tree, placed at the end of its container, before its values are read.
 * @param {UmbBlockValueTreeLayoutEntry} entry - The layout entry.
 * @param {UmbBlockValueTreeContainer} container - The container.
 * @param {UmbBlockDataModel | undefined} data - The content of the block; none for an element of the library.
 * @param {UmbBlockDataModel | undefined} settingsData - The settings of the block, if any.
 * @returns {UmbBlockValueTreeBlock} The block.
 */
function newBlock(
	entry: UmbBlockValueTreeLayoutEntry,
	container: UmbBlockValueTreeContainer,
	data: UmbBlockDataModel | undefined,
	settingsData: UmbBlockDataModel | undefined,
): UmbBlockValueTreeBlock {
	return {
		key: placementKeyOf(entry),
		contentKey: entry.contentKey,
		external: entry.isExternalContent === true || undefined,
		contentTypeKey: data?.contentTypeKey ?? '',
		settingsTypeKey: settingsData?.contentTypeKey,
		containerId: container.id,
		parentKey: container.parentKey,
		index: container.keys.length,
		columnSpan: entry.columnSpan,
		rowSpan: entry.columnSpan === undefined ? undefined : (entry.rowSpan ?? 1),
		values: [],
		settings: [],
	};
}

/**
 * The blocks nested in a block, at any depth, in the order they appear.
 * @param {UmbBlockValueTree} tree - The tree.
 * @param {string} key - The key of the block.
 * @returns {Array<string>} The keys of the nested blocks.
 */
export function umbBlockValueTreeDescendantsOf(tree: UmbBlockValueTree, key: string): Array<string> {
	const result: Array<string> = [];
	const walk = (parentKey: string) => {
		for (const container of tree.childContainers.get(parentKey) ?? []) {
			for (const childKey of container.keys) {
				result.push(childKey);
				walk(childKey);
			}
		}
	};
	walk(key);
	return result;
}
