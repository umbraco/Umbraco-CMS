import { umbHtmlToText } from './html-to-text.function.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { UmbLocalizationController } from '@umbraco-cms/backoffice/localization-api';
import {
	umbParsePropertyValue,
	umbTextDiff,
	type UmbPropertyValueDiffApi,
	type UmbPropertyValueDiffArgs,
	type UmbPropertyValueDiffModel,
	type UmbPropertyValueTextDiffModel,
} from '@umbraco-cms/backoffice/property';
import { UmbBlockPropertyValueDiffApi, umbRichTextBlocksOf } from '@umbraco-cms/backoffice/block';

// The tags that place a block in the markup. The blocks are compared as blocks, so the tags are left out of the text.
const BLOCK_TAG = /<umb-rte-block(?:-inline)?\b[^>]*>(?:[\s\S]*?<\/umb-rte-block(?:-inline)?>)?/g;

/** The alias of the change to the text of a rich text value that holds blocks. */
export const UMB_RICH_TEXT_DIFF_MARKUP_ALIAS = 'markup';

/**
 * Compares two rich text values by the text a reader sees, and the blocks in them block by block. When only the
 * markup of the text differs, the markup is compared and the comparison says so.
 */
export class UmbBlockRtePropertyValueDiffApi extends UmbControllerBase implements UmbPropertyValueDiffApi {
	#blockDiff?: UmbBlockPropertyValueDiffApi;
	#localize = new UmbLocalizationController(this);

	/**
	 * Compares the blocks. Created when first used, by `createBlockDiff`.
	 * @returns {UmbBlockPropertyValueDiffApi} The block comparison.
	 */
	protected get blockDiff(): UmbBlockPropertyValueDiffApi {
		return (this.#blockDiff ??= this.createBlockDiff());
	}

	/**
	 * Creates what compares the blocks. A subclass may compare them otherwise, for example a test that compares them
	 * without loading their element types.
	 * @returns {UmbBlockPropertyValueDiffApi} The block comparison.
	 */
	protected createBlockDiff(): UmbBlockPropertyValueDiffApi {
		return new UmbBlockPropertyValueDiffApi(this);
	}

	async diff(args: UmbPropertyValueDiffArgs): Promise<UmbPropertyValueDiffModel> {
		const before = umbParsePropertyValue(args.before);
		const after = umbParsePropertyValue(args.after);
		const text = compareMarkup(markupOf(before), markupOf(after));
		const beforeBlocks = umbRichTextBlocksOf(before);
		const afterBlocks = umbRichTextBlocksOf(after);
		if (!beforeBlocks && !afterBlocks) return text;

		const blocks = await this.blockDiff.diff({ ...args, before: beforeBlocks, after: afterBlocks });
		const entries = blocks.type === 'entries' ? blocks.entries : [];
		const label = this.#localize.term('propertyValueDiff_text');
		const properties = text.changed ? [{ alias: UMB_RICH_TEXT_DIFF_MARKUP_ALIAS, label, diff: text }] : [];
		return { type: 'entries', changed: text.changed || blocks.changed, properties, entries };
	}

	async toText(value: unknown): Promise<string> {
		return umbHtmlToText(markupOf(umbParsePropertyValue(value)));
	}
}

/**
 * Compares two pieces of markup by their text, or by their markup when only that differs.
 * @param {string} before - The markup the comparison starts from.
 * @param {string} after - The markup the comparison ends at.
 * @returns {UmbPropertyValueTextDiffModel} The comparison.
 */
function compareMarkup(before: string, after: string): UmbPropertyValueTextDiffModel {
	if (before === after) return umbTextDiff(before, after);
	const beforeText = umbHtmlToText(before);
	const afterText = umbHtmlToText(after);
	if (beforeText === afterText) return { ...umbTextDiff(before, after), formattingOnly: true };
	return umbTextDiff(beforeText, afterText);
}

/**
 * The markup of a rich text value, given as an object or as plain markup, without the tags that place blocks.
 * @param {unknown} value - The parsed value.
 * @returns {string} The markup.
 */
function markupOf(value: unknown): string {
	const markup = typeof value === 'string' ? value : (value as { markup?: unknown } | null | undefined)?.markup;
	return typeof markup === 'string' ? markup.replace(BLOCK_TAG, '') : '';
}

export { UmbBlockRtePropertyValueDiffApi as api };
