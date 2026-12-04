import type { UmbBlockDataModel, UmbBlockValueType } from '../types.js';
import type { UmbPropertyValueDiffModel, UmbPropertyValueEntriesDiffModel } from '@umbraco-cms/backoffice/property';

export const UMB_TEST_TEXT_BLOCK_TYPE = '00000000-0000-4000-8000-0000000000a1';
export const UMB_TEST_SECTION_BLOCK_TYPE = '00000000-0000-4000-8000-0000000000a2';

/** A block of a test value: its text is held in a `headline` value. */
export interface UmbTestBlock {
	key: string;
	type?: string;
	headline?: string;
	columnSpan?: number;
	/** Blocks in the areas of the block, by area key. */
	areas?: Record<string, Array<UmbTestBlock>>;
	/** Blocks in a Block List value of the block, `items`. */
	nested?: Array<UmbTestBlock>;
	/** Blocks in a rich text value of the block, `body`. */
	richText?: Array<UmbTestBlock>;
}

/**
 * A Block Grid value holding the blocks.
 * @param {Array<UmbTestBlock>} blocks - The blocks.
 * @returns {UmbBlockValueType} The value.
 */
export function umbTestBlockGrid(blocks: Array<UmbTestBlock>): UmbBlockValueType {
	const contentData: Array<UmbBlockDataModel> = [];
	const layoutOf = (block: UmbTestBlock): Record<string, unknown> => {
		contentData.push(dataOf(block));
		return {
			contentKey: block.key,
			columnSpan: block.columnSpan ?? 12,
			rowSpan: 1,
			areas: Object.entries(block.areas ?? {}).map(([key, items]) => ({ key, items: items.map(layoutOf) })),
		};
	};
	const layout = blocks.map(layoutOf);
	return { layout: { 'Umbraco.BlockGrid': layout as never }, contentData, settingsData: [], expose: [] };
}

/**
 * The content of a block, with the values holding its nested blocks.
 * @param {UmbTestBlock} block - The block.
 * @returns {UmbBlockDataModel} The content.
 */
function dataOf(block: UmbTestBlock): UmbBlockDataModel {
	const value = (alias: string, editorAlias: string, value: unknown) => ({
		alias,
		editorAlias,
		culture: null,
		segment: null,
		value,
	});
	const values = [value('headline', 'Umbraco.TextBox', block.headline ?? '')];
	if (block.nested) {
		const list = {
			layout: { 'Umbraco.BlockList': block.nested.map((x) => ({ contentKey: x.key })) },
			contentData: block.nested.map(dataOf),
			settingsData: [],
			expose: [],
		};
		values.push(value('items', 'Umbraco.BlockList', JSON.stringify(list)));
	}
	if (block.richText) {
		const markup = block.richText.map((x) => `<umb-rte-block data-content-key="${x.key}"></umb-rte-block>`).join('');
		const blocks = {
			layout: { 'Umbraco.RichText': block.richText.map((x) => ({ contentKey: x.key })) },
			contentData: block.richText.map(dataOf),
			settingsData: [],
			expose: [],
		};
		values.push(value('body', 'Umbraco.RichText', { markup, blocks }));
	}
	return { key: block.key, contentTypeKey: block.type ?? UMB_TEST_TEXT_BLOCK_TYPE, values };
}

/**
 * Asserts that a comparison lists parts, so that a test can read them.
 * @param {UmbPropertyValueDiffModel} diff - The comparison.
 * @returns {UmbPropertyValueEntriesDiffModel} The comparison.
 */
export function umbExpectEntries(diff: UmbPropertyValueDiffModel): UmbPropertyValueEntriesDiffModel {
	if (diff.type !== 'entries') throw new Error(`Expected a comparison by part, got a ${diff.type} comparison.`);
	return diff;
}
