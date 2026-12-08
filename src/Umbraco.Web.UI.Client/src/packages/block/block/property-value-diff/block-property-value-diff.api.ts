import type { UmbBlockValueType } from '../types.js';
import { buildBlockLabelValueObject } from '../workspace/block-workspace-label-value.function.js';
import { UmbBlockDiffSchemaController, type UmbBlockDiffElementTypeModel } from './block-diff-schema.controller.js';
import {
	UMB_BLOCK_DIFF_LIBRARY_ELEMENT_ALIAS,
	UMB_BLOCK_DIFF_SETTINGS_ALIAS_PREFIX,
	UMB_BLOCK_DIFF_SIZE_ALIAS,
} from './constants.js';
import {
	umbBlockValueTreeDescendantsOf,
	umbBlockValueTreeRootOf,
	umbBuildBlockValueTree,
	umbIsBlockValue,
	umbRichTextBlocksOf,
	type UmbBlockValueTree,
	type UmbBlockValueTreeBlock,
	type UmbBlockValueTreeValue,
} from './block-value-tree.function.js';
import { umbCompareBlockValueTrees, type UmbBlockValueTreeChange } from './block-value-tree-compare.function.js';
import { umbTextSimilarity } from './text-similarity.function.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { UmbLocalizationController } from '@umbraco-cms/backoffice/localization-api';
import {
	UmbPropertyValueDiffController,
	umbParsePropertyValue,
	type UmbPropertyValueDiffApi,
	type UmbPropertyValueDiffArgs,
	type UmbPropertyValueDiffContentLineModel,
	type UmbPropertyValueDiffContextArgs,
	type UmbPropertyValueDiffEntryModel,
	type UmbPropertyValueDiffLabelModel,
	type UmbPropertyValueDiffModel,
	type UmbPropertyValueDiffPositionModel,
	type UmbPropertyValueDiffPropertyModel,
	type UmbPropertyValueTextDiffModel,
} from '@umbraco-cms/backoffice/property';

const EXCERPT_LENGTH = 60;

/** The groups the changes to a block are shown in, in this order. */
const UMB_BLOCK_DIFF_GROUP = { libraryElement: 0, content: 1, size: 2, settings: 3 } as const;
type UmbBlockDiffGroup = (typeof UMB_BLOCK_DIFF_GROUP)[keyof typeof UMB_BLOCK_DIFF_GROUP];

// A UFM label that reads values ({=alias}, {umbValue: alias}) or filters ($index, $settings) already tells blocks
// apart, so the excerpt is only added to a fixed label.
const LABEL_READS_VALUES = /\{|\$/;

interface UmbBlockDiffSide {
	tree: UmbBlockValueTree;
	/** The text of each block's own values, without its nested blocks, by block key. */
	ownText: Map<string, string>;
	/** The text of each block with its nested blocks, by block key, to compare blocks by. */
	textWithDescendants: Map<string, string>;
	/** The data type of the property, which configures the top level blocks. */
	dataTypeUnique?: string;
}

type UmbBlockDiffPropertyModel = UmbPropertyValueDiffPropertyModel & { group: UmbBlockDiffGroup; order: number };

/** What names the values of a block, and how to report the changes to them. */
interface UmbBlockDiffValuesReport {
	/** The element type that names and orders the values. */
	elementType: UmbBlockDiffElementTypeModel | undefined;
	culture: string | null;
	/** The group the changes are shown in. */
	group: UmbBlockDiffGroup;
	/** Put before each alias. */
	aliasPrefix?: string;
	/** Makes the label from the name of the property. */
	label?: (name: string) => string;
}

type UmbBlockValueTreeAddedOrRemoved = Extract<UmbBlockValueTreeChange, { kind: 'added' | 'removed' }>;
type UmbBlockValueTreeKeptOrReplaced = Extract<UmbBlockValueTreeChange, { kind: 'kept' | 'replaced' }>;

/** An added or removed block's content being read into lines. */
interface UmbBlockDiffContentWalk {
	side: UmbBlockDiffSide;
	culture: string | null;
	lines: Array<UmbPropertyValueDiffContentLineModel>;
}

/**
 * Compares two block values block by block: what changed in each block, and which blocks were added, removed,
 * moved, or deleted and added again. Blocks nested in values or areas are followed through the whole value.
 */
export class UmbBlockPropertyValueDiffApi
	extends UmbControllerBase
	implements UmbPropertyValueDiffApi<UmbBlockValueType>
{
	#schema?: UmbBlockDiffSchemaController;
	#values = new UmbPropertyValueDiffController(this);
	#localize = new UmbLocalizationController(this);

	/**
	 * Names element types, properties and areas. Created when first used, by `createSchema`.
	 * @returns {UmbBlockDiffSchemaController} The schema.
	 */
	protected get schema(): UmbBlockDiffSchemaController {
		return (this.#schema ??= this.createSchema());
	}

	/**
	 * Creates what names element types, properties and areas. A subclass may name them otherwise, for example a test
	 * that names them without loading them.
	 * @returns {UmbBlockDiffSchemaController} The schema.
	 */
	protected createSchema(): UmbBlockDiffSchemaController {
		return new UmbBlockDiffSchemaController(this);
	}

	async diff(args: UmbPropertyValueDiffArgs<UmbBlockValueType>): Promise<UmbPropertyValueDiffModel> {
		const culture = args.culture ?? null;
		const before = await this.#readSide(umbBuildBlockValueTree(args.before, culture), culture, args.dataTypeUnique);
		const after = await this.#readSide(umbBuildBlockValueTree(args.after, culture), culture, args.dataTypeUnique);
		const changes = umbCompareBlockValueTrees(before.tree, after.tree, {
			similarity: (b, a) =>
				umbTextSimilarity(before.textWithDescendants.get(b.key) ?? '', after.textWithDescendants.get(a.key) ?? ''),
		});

		const entries: Array<UmbPropertyValueDiffEntryModel> = [];
		for (const change of changes) {
			const entry =
				change.kind === 'added' || change.kind === 'removed'
					? await this.#addedOrRemovedEntry(change.kind === 'added' ? after : before, change, culture)
					: await this.#keptEntry(before, after, change, culture);
			if (entry) entries.push(entry);
		}
		return { type: 'entries', changed: entries.length > 0, entries };
	}

	/**
	 * The entry of a block that is only in one of the values, with what it holds.
	 * @param {UmbBlockDiffSide} side - The value holding the block.
	 * @param {UmbBlockValueTreeAddedOrRemoved} change - The block that was added or removed.
	 * @param {string | null} culture - The culture.
	 * @returns {Promise<UmbPropertyValueDiffEntryModel>} The entry.
	 */
	async #addedOrRemovedEntry(
		side: UmbBlockDiffSide,
		change: UmbBlockValueTreeAddedOrRemoved,
		culture: string | null,
	): Promise<UmbPropertyValueDiffEntryModel> {
		const block = side.tree.blocks.get(change.kind === 'added' ? change.after : change.before)!;
		return {
			key: block.key,
			kind: change.kind,
			path: await this.#path(side, block),
			label: await this.#label(side, block),
			properties: [],
			content: await this.#content(side, block, culture),
			descendants: change.descendants,
		};
	}

	/**
	 * The entry of a block that is in both values, if it changed or moved.
	 * @param {UmbBlockDiffSide} before - The first value.
	 * @param {UmbBlockDiffSide} after - The second value.
	 * @param {UmbBlockValueTreeKeptOrReplaced} change - How the block relates to the other value.
	 * @param {string | null} culture - The culture.
	 * @returns {Promise<UmbPropertyValueDiffEntryModel | undefined>} The entry, or nothing for a block that did not change.
	 */
	async #keptEntry(
		before: UmbBlockDiffSide,
		after: UmbBlockDiffSide,
		change: UmbBlockValueTreeKeptOrReplaced,
		culture: string | null,
	): Promise<UmbPropertyValueDiffEntryModel | undefined> {
		const from = before.tree.blocks.get(change.before)!;
		const to = after.tree.blocks.get(change.after)!;
		const properties = await this.#properties(from, to, culture);
		if (!properties.length && !change.moved && change.kind === 'kept') return undefined;
		return {
			key: to.key,
			kind: change.kind === 'replaced' ? 'replaced' : properties.length ? 'changed' : 'moved',
			path: await this.#path(after, to),
			label: await this.#label(after, to),
			properties,
			move: change.moved
				? { from: await this.#position(before, from, after), to: await this.#position(after, to, after) }
				: undefined,
		};
	}

	async toText(
		value: UmbBlockValueType | undefined,
		args: UmbPropertyValueDiffContextArgs<UmbBlockValueType>,
	): Promise<string> {
		const culture = args.culture ?? null;
		const side = await this.#readSide(umbBuildBlockValueTree(value, culture), culture, args.dataTypeUnique);
		const root = umbBlockValueTreeRootOf(side.tree);
		const lines: Array<string> = [];
		for (const key of root.keys) {
			const name = (await this.#elementTypeOf(side.tree.blocks.get(key)!))?.name;
			lines.push([name, side.textWithDescendants.get(key)].filter((x) => x).join(' '));
		}
		return lines.join('\n');
	}

	/**
	 * Reads the text of every block, its nested blocks included, so that blocks can be compared for similarity. The
	 * name of the element type is left out: only blocks of the same type are compared, so it would only add likeness.
	 * @param {UmbBlockValueTree} tree - The tree.
	 * @param {string | null} culture - The culture.
	 * @param {string} [dataTypeUnique] - The data type of the property.
	 * @returns {Promise<UmbBlockDiffSide>} The tree and the texts.
	 */
	async #readSide(
		tree: UmbBlockValueTree,
		culture: string | null,
		dataTypeUnique: string | undefined,
	): Promise<UmbBlockDiffSide> {
		const ownText = new Map<string, string>();
		for (const block of tree.blocks.values()) {
			const elementType = await this.#elementTypeOf(block);
			const texts: Array<string> = [];
			for (const value of block.values) {
				if (isOnlyBlocks(value)) continue;
				texts.push(await this.#toText(value, elementType, culture));
			}
			ownText.set(block.key, texts.join(' ').trim());
		}
		const textWithDescendants = new Map<string, string>();
		for (const key of tree.blocks.keys()) {
			const nested = umbBlockValueTreeDescendantsOf(tree, key).map((x) => ownText.get(x));
			textWithDescendants.set(key, [ownText.get(key), ...nested].filter((x) => x).join(' '));
		}
		return { tree, ownText, textWithDescendants, dataTypeUnique };
	}

	/**
	 * What changed in a block that is in both values: which library element it shows, its values, its size and its
	 * settings, in that order. Blocks nested in its values are left out, as they are compared as blocks.
	 * @param {UmbBlockValueTreeBlock} from - The block in the first value.
	 * @param {UmbBlockValueTreeBlock} to - The block in the second value.
	 * @param {string | null} culture - The culture.
	 * @returns {Promise<Array<UmbPropertyValueDiffPropertyModel>>} The changes.
	 */
	async #properties(
		from: UmbBlockValueTreeBlock,
		to: UmbBlockValueTreeBlock,
		culture: string | null,
	): Promise<Array<UmbPropertyValueDiffPropertyModel>> {
		const properties: Array<UmbBlockDiffPropertyModel> = [];
		// The same placement now refers to another library element. A block deleted and added back is not one placement.
		// The elements are told apart by key, as both are named by the same element type.
		if (from.key === to.key && from.contentKey !== to.contentKey) {
			properties.push({
				alias: UMB_BLOCK_DIFF_LIBRARY_ELEMENT_ALIAS,
				label: this.#localize.term('blockEditor_diffLibraryElement'),
				diff: replacement(from.contentKey, to.contentKey),
				group: UMB_BLOCK_DIFF_GROUP.libraryElement,
				order: 0,
			});
		}
		properties.push(
			...(await this.#compareValues(from.values, to.values, {
				elementType: await this.#elementTypeOf(to),
				culture,
				group: UMB_BLOCK_DIFF_GROUP.content,
			})),
		);
		const fromSize = sizeOf(from);
		const toSize = sizeOf(to);
		if (fromSize !== toSize) {
			properties.push({
				alias: UMB_BLOCK_DIFF_SIZE_ALIAS,
				label: this.#localize.term('blockEditor_diffSize'),
				diff: replacement(fromSize, toSize),
				group: UMB_BLOCK_DIFF_GROUP.size,
				order: 0,
			});
		}
		properties.push(
			...(await this.#compareValues(from.settings, to.settings, {
				elementType: to.settingsTypeKey ? await this.schema.elementType(to.settingsTypeKey) : undefined,
				culture,
				group: UMB_BLOCK_DIFF_GROUP.settings,
				aliasPrefix: UMB_BLOCK_DIFF_SETTINGS_ALIAS_PREFIX,
				label: (name) => this.#localize.term('blockEditor_diffSetting', name),
			})),
		);
		return properties
			.sort((a, b) => a.group - b.group || a.order - b.order)
			.map(({ group: _group, order: _order, ...property }) => property);
	}

	/**
	 * Compares the values of a block, each with the comparison of its editor.
	 * @param {Array<UmbBlockValueTreeValue>} before - The values in the first value.
	 * @param {Array<UmbBlockValueTreeValue>} after - The values in the second value.
	 * @param {UmbBlockDiffValuesReport} report - What names the values, and how to report the changes.
	 * @returns {Promise<Array<UmbBlockDiffPropertyModel>>} The values that changed.
	 */
	async #compareValues(
		before: Array<UmbBlockValueTreeValue>,
		after: Array<UmbBlockValueTreeValue>,
		report: UmbBlockDiffValuesReport,
	): Promise<Array<UmbBlockDiffPropertyModel>> {
		const properties: Array<UmbBlockDiffPropertyModel> = [];
		const aliases = [...new Set([...before.map((x) => x.alias), ...after.map((x) => x.alias)])];
		for (const alias of aliases) {
			const property = await this.#compareValue(
				alias,
				before.find((x) => x.alias === alias),
				after.find((x) => x.alias === alias),
				report,
			);
			if (property) properties.push(property);
		}
		return properties;
	}

	/**
	 * Compares one value of a block with the comparison of its editor. A value holding only blocks is left out, as
	 * its blocks are compared as blocks.
	 * @param {string} alias - The alias of the value.
	 * @param {UmbBlockValueTreeValue | undefined} before - The value in the first value, if any.
	 * @param {UmbBlockValueTreeValue | undefined} after - The value in the second value, if any.
	 * @param {UmbBlockDiffValuesReport} report - What names the value, and how to report the change.
	 * @returns {Promise<UmbBlockDiffPropertyModel | undefined>} The change, if the value changed.
	 */
	async #compareValue(
		alias: string,
		before: UmbBlockValueTreeValue | undefined,
		after: UmbBlockValueTreeValue | undefined,
		report: UmbBlockDiffValuesReport,
	): Promise<UmbBlockDiffPropertyModel | undefined> {
		if ([before, after].some((x) => x && isOnlyBlocks(x))) return undefined;
		const property = report.elementType?.properties.get(alias);
		const diff = await this.#values.diff({
			before: withoutBlocks(before?.value),
			after: withoutBlocks(after?.value),
			editorAlias: after?.editorAlias ?? before?.editorAlias ?? '',
			dataTypeUnique: property?.dataTypeUnique,
			culture: report.culture,
		});
		if (!diff.changed) return undefined;
		const name = property?.name ?? alias;
		return {
			alias: `${report.aliasPrefix ?? ''}${alias}`,
			label: report.label?.(name) ?? name,
			diff,
			group: report.group,
			order: property?.order ?? 0,
		};
	}

	/**
	 * Names a block as its editor does: by the label configured for its type, else by its element type, with the
	 * start of its text when the label alone does not tell blocks of a type apart.
	 * @param {UmbBlockDiffSide} side - The value holding the block.
	 * @param {UmbBlockValueTreeBlock} block - The block.
	 * @returns {Promise<UmbPropertyValueDiffLabelModel>} The label.
	 */
	async #label(side: UmbBlockDiffSide, block: UmbBlockValueTreeBlock): Promise<UmbPropertyValueDiffLabelModel> {
		const elementType = await this.#elementTypeOf(block);
		const config = await this.schema.blockConfig(await this.#dataTypeOf(side, block.containerId));
		const markdown = config.labels.get(block.contentTypeKey);
		const name =
			elementType?.name ??
			this.#localize.term(block.external ? 'blockEditor_diffLibraryElement' : 'blockEditor_diffUnknownBlock');
		const readsValues = !!markdown && LABEL_READS_VALUES.test(markdown);
		return {
			name,
			markdown,
			value: buildBlockLabelValueObject(block.values, block.settings, block.index),
			excerpt: readsValues ? undefined : excerptOf(side.ownText.get(block.key) ?? ''),
		};
	}

	/**
	 * The element type of a block's content, when it is known: the value holds no content for a library element.
	 * @param {UmbBlockValueTreeBlock} block - The block.
	 * @returns {Promise<UmbBlockDiffElementTypeModel | undefined>} The element type.
	 */
	async #elementTypeOf(block: UmbBlockValueTreeBlock): Promise<UmbBlockDiffElementTypeModel | undefined> {
		return block.contentTypeKey ? this.schema.elementType(block.contentTypeKey) : undefined;
	}

	/**
	 * The labels of the blocks holding a block, outermost first.
	 * @param {UmbBlockDiffSide} side - The value holding the block.
	 * @param {UmbBlockValueTreeBlock} block - The block.
	 * @returns {Promise<Array<UmbPropertyValueDiffLabelModel>>} The labels.
	 */
	async #path(side: UmbBlockDiffSide, block: UmbBlockValueTreeBlock): Promise<Array<UmbPropertyValueDiffLabelModel>> {
		const path: Array<UmbPropertyValueDiffLabelModel> = [];
		let parent = block.parentKey ? side.tree.blocks.get(block.parentKey) : undefined;
		while (parent) {
			path.unshift(await this.#label(side, parent));
			parent = parent.parentKey ? side.tree.blocks.get(parent.parentKey) : undefined;
		}
		return path;
	}

	/**
	 * Where a block is in a value: its index in its container, and the block, area or value holding it.
	 * @param {UmbBlockDiffSide} side - The value holding the block.
	 * @param {UmbBlockValueTreeBlock} block - The block.
	 * @param {UmbBlockDiffSide} preferLabelsFrom - The value to label the parent block from when the parent is in it,
	 * so that the parent reads the same at both ends of a move.
	 * @returns {Promise<UmbPropertyValueDiffPositionModel>} The position.
	 */
	async #position(
		side: UmbBlockDiffSide,
		block: UmbBlockValueTreeBlock,
		preferLabelsFrom: UmbBlockDiffSide,
	): Promise<UmbPropertyValueDiffPositionModel> {
		const container = side.tree.containers.get(block.containerId)!;
		const position: UmbPropertyValueDiffPositionModel = {
			container: '',
			index: block.index,
			total: container.keys.length,
		};
		if (!container.parentKey) return position;
		const parent = side.tree.blocks.get(container.parentKey)!;
		const preferredParent = preferLabelsFrom.tree.blocks.get(parent.key);
		position.parent = preferredParent
			? await this.#label(preferLabelsFrom, preferredParent)
			: await this.#label(side, parent);
		if (container.areaKey !== undefined) {
			const config = await this.schema.blockConfig(await this.#dataTypeOf(side, parent.containerId));
			position.container = config.areas.get(container.areaKey) ?? container.areaKey;
		} else if (container.valueAlias) {
			const elementType = await this.#elementTypeOf(parent);
			position.container = elementType?.properties.get(container.valueAlias)?.name ?? container.valueAlias;
		}
		return position;
	}

	/**
	 * What an added or removed block holds: its values in the order its editor shows them, and the blocks nested in
	 * its values and areas, each followed by what it holds.
	 * @param {UmbBlockDiffSide} side - The value holding the block.
	 * @param {UmbBlockValueTreeBlock} block - The block.
	 * @param {string | null} culture - The culture.
	 * @returns {Promise<Array<UmbPropertyValueDiffContentLineModel>>} The lines.
	 */
	async #content(
		side: UmbBlockDiffSide,
		block: UmbBlockValueTreeBlock,
		culture: string | null,
	): Promise<Array<UmbPropertyValueDiffContentLineModel>> {
		const walk: UmbBlockDiffContentWalk = { side, culture, lines: [] };
		await this.#addContent(walk, block, 0);
		return walk.lines;
	}

	/**
	 * Adds the lines of a block's content: each of its values, followed by the blocks nested in it, and then the
	 * blocks in its areas.
	 * @param {UmbBlockDiffContentWalk} walk - The content being read.
	 * @param {UmbBlockValueTreeBlock} block - The block.
	 * @param {number} depth - How deep the block's values are nested.
	 */
	async #addContent(walk: UmbBlockDiffContentWalk, block: UmbBlockValueTreeBlock, depth: number) {
		const elementType = await this.#elementTypeOf(block);
		const orderOf = (alias: string) => elementType?.properties.get(alias)?.order ?? 0;
		const ordered = [...block.values].sort((a, b) => orderOf(a.alias) - orderOf(b.alias));
		for (const value of ordered) {
			await this.#addValueLine(walk, value, elementType, depth);
			const container = value.containerId ? walk.side.tree.containers.get(value.containerId) : undefined;
			await this.#addNestedBlocks(walk, container?.keys ?? [], depth);
		}
		const areas = (walk.side.tree.childContainers.get(block.key) ?? []).filter((x) => x.areaKey !== undefined);
		for (const area of areas) await this.#addNestedBlocks(walk, area.keys, depth);
	}

	/**
	 * Adds the line of a value of a block, unless it holds only blocks or has no text.
	 * @param {UmbBlockDiffContentWalk} walk - The content being read.
	 * @param {UmbBlockValueTreeValue} value - The value.
	 * @param {UmbBlockDiffElementTypeModel | undefined} elementType - The element type that names the value.
	 * @param {number} depth - How deep the value is nested.
	 */
	async #addValueLine(
		walk: UmbBlockDiffContentWalk,
		value: UmbBlockValueTreeValue,
		elementType: UmbBlockDiffElementTypeModel | undefined,
		depth: number,
	) {
		if (isOnlyBlocks(value)) return;
		const text = await this.#toText(value, elementType, walk.culture);
		if (!text.trim()) return;
		walk.lines.push({ depth, label: elementType?.properties.get(value.alias)?.name ?? value.alias, text });
	}

	/**
	 * Adds the blocks nested in a block, each named and followed by what it holds.
	 * @param {UmbBlockDiffContentWalk} walk - The content being read.
	 * @param {Array<string>} keys - The keys of the nested blocks.
	 * @param {number} depth - How deep the blocks are nested.
	 */
	async #addNestedBlocks(walk: UmbBlockDiffContentWalk, keys: Array<string>, depth: number) {
		for (const key of keys) {
			const child = walk.side.tree.blocks.get(key)!;
			walk.lines.push({ depth, part: await this.#label(walk.side, child) });
			await this.#addContent(walk, child, depth + 1);
		}
	}

	async #toText(
		value: UmbBlockValueTreeValue,
		elementType: UmbBlockDiffElementTypeModel | undefined,
		culture: string | null,
	): Promise<string> {
		return this.#values.toText(withoutBlocks(value.value), {
			editorAlias: value.editorAlias ?? '',
			dataTypeUnique: elementType?.properties.get(value.alias)?.dataTypeUnique,
			culture,
		});
	}

	/**
	 * The data type that configures the blocks of a container: the property's own for the top level, the parent's
	 * for its areas, and the data type of the value for blocks nested in a value.
	 * @param {UmbBlockDiffSide} side - The tree and the data type of the property.
	 * @param {string} containerId - The container.
	 * @returns {Promise<string | undefined>} The data type.
	 */
	async #dataTypeOf(side: UmbBlockDiffSide, containerId: string): Promise<string | undefined> {
		const container = side.tree.containers.get(containerId);
		if (!container?.parentKey) return side.dataTypeUnique;
		const parent = side.tree.blocks.get(container.parentKey)!;
		if (container.areaKey !== undefined) return this.#dataTypeOf(side, parent.containerId);
		const elementType = await this.#elementTypeOf(parent);
		return elementType?.properties.get(container.valueAlias!)?.dataTypeUnique;
	}
}

/**
 * Whether a value holds nothing but blocks, which are compared as blocks of the tree rather than as a value.
 * @param {UmbBlockValueTreeValue} value - The value.
 * @returns {boolean} True if the value is a block value.
 */
function isOnlyBlocks(value: UmbBlockValueTreeValue): boolean {
	return value.containerId !== undefined && umbIsBlockValue(umbParsePropertyValue(value.value));
}

/**
 * A value that holds blocks besides its own content, like rich text, without the blocks, which are compared as
 * blocks of the tree.
 * @param {unknown} value - The value.
 * @returns {unknown} The value without its blocks.
 */
function withoutBlocks(value: unknown): unknown {
	const parsed = umbParsePropertyValue(value);
	if (!umbRichTextBlocksOf(parsed)) return value;
	return { ...(parsed as object), blocks: undefined };
}

/**
 * The size of a block as its editor shows it, like 6 × 1.
 * @param {UmbBlockValueTreeBlock} block - The block.
 * @returns {string} The size, or nothing for a layout that does not size its blocks.
 */
function sizeOf(block: UmbBlockValueTreeBlock): string {
	return block.columnSpan === undefined ? '' : `${block.columnSpan} × ${block.rowSpan ?? 1}`;
}

/**
 * The start of the text of a block, to tell apart blocks of the same type.
 * @param {string} text - The text of the block's own values.
 * @returns {string | undefined} The excerpt, or nothing when the block has no text of its own.
 */
function excerptOf(text: string): string | undefined {
	const rest = text.replace(/\s+/g, ' ').trim();
	if (!rest) return undefined;
	return rest.length > EXCERPT_LENGTH ? `${rest.slice(0, EXCERPT_LENGTH - 1)}…` : rest;
}

/**
 * A change shown as one value replaced by another, like a block resized from 6 × 1 to 12 × 1.
 * @param {string} from - The value before.
 * @param {string} to - The value after.
 * @returns {UmbPropertyValueTextDiffModel} The change.
 */
function replacement(from: string, to: string): UmbPropertyValueTextDiffModel {
	return {
		type: 'text',
		changed: true,
		changes: [
			{ value: from, count: 1, added: false, removed: true },
			{ value: ' → ', count: 1, added: false, removed: false },
			{ value: to, count: 1, added: true, removed: false },
		],
	};
}

export { UmbBlockPropertyValueDiffApi as api };
