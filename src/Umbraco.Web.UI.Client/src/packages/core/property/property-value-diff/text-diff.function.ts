import type { UmbPropertyValueTextDiffModel } from './types.js';
import { diffWords } from '@umbraco-cms/backoffice/utils';

/**
 * Compares two texts word by word.
 * @param {string} before - The text the comparison starts from.
 * @param {string} after - The text the comparison ends at.
 * @returns {UmbPropertyValueTextDiffModel} The comparison.
 */
export function umbTextDiff(before: string, after: string): UmbPropertyValueTextDiffModel {
	if (before === after) {
		return {
			type: 'text',
			changed: false,
			changes: before ? [{ value: before, count: 1, added: false, removed: false }] : [],
		};
	}
	return { type: 'text', changed: true, changes: diffWords(before, after) };
}
