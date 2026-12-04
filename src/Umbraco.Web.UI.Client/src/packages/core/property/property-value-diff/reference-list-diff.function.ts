import type {
	UmbPropertyValueDiffContentLineModel,
	UmbPropertyValueDiffEntryModel,
	UmbPropertyValueDiffLabelModel,
	UmbPropertyValueDiffPropertyModel,
	UmbPropertyValueDiffReferenceFieldModel,
	UmbPropertyValueDiffReferenceModel,
	UmbPropertyValueEntriesDiffModel,
} from './types.js';
import { umbTextDiff } from './text-diff.function.js';
import { umbLongestCommonSubsequence } from '@umbraco-cms/backoffice/utils';

// Joins a repeated key to its count. Cannot occur in a key, so that a suffixed key never equals another key.
const REPEAT_SEPARATOR = String.fromCharCode(0);

/**
 * Compares two lists of items by key: which items were added, removed or moved, and which fields of the others
 * changed. An item counts as moved when it is out of the longest run of items that kept their order and is at
 * another position. Where two different items would read the same, their labels keep their `id`.
 * @param {Array<UmbPropertyValueDiffReferenceModel>} before - The items the comparison starts from.
 * @param {Array<UmbPropertyValueDiffReferenceModel>} after - The items the comparison ends at.
 * @returns {UmbPropertyValueEntriesDiffModel} One entry per item that changed, in the order of `after`, with removed
 * items placed after the item they followed.
 */
export function umbDiffReferenceLists(
	before: Array<UmbPropertyValueDiffReferenceModel>,
	after: Array<UmbPropertyValueDiffReferenceModel>,
): UmbPropertyValueEntriesDiffModel {
	const beforeItems = withUniqueKeys(before);
	const afterItems = withUniqueKeys(after);
	const beforeIndex = new Map(beforeItems.map((x, index) => [x.key, index]));
	const afterIndex = new Map(afterItems.map((x, index) => [x.key, index]));
	const kept = umbLongestCommonSubsequence(
		beforeItems.map((x) => x.key).filter((key) => afterIndex.has(key)),
		afterItems.map((x) => x.key).filter((key) => beforeIndex.has(key)),
	);
	const label = labeller([...beforeItems, ...afterItems]);

	// Each entry is ordered by the position of its item in `after`. A removed item is ordered half a step after the
	// item it followed, or before all items when no item it followed is left.
	const ordered: Array<{ order: number; entry: UmbPropertyValueDiffEntryModel }> = [];
	afterItems.forEach((item, index) => {
		const previousIndex = beforeIndex.get(item.key);
		if (previousIndex === undefined) {
			ordered.push({ order: index, entry: addedOrRemoved(item, 'added', label(item)) });
			return;
		}
		const properties = compareFields(beforeItems[previousIndex], item);
		const moved = !kept.has(item.key) && previousIndex !== index;
		if (!properties.length && !moved) return;
		ordered.push({
			order: index,
			entry: {
				key: item.key,
				kind: properties.length ? 'changed' : 'moved',
				path: [],
				label: label(item),
				properties,
				move: moved
					? {
							from: { container: '', index: previousIndex, total: beforeItems.length },
							to: { container: '', index, total: afterItems.length },
						}
					: undefined,
			},
		});
	});
	beforeItems.forEach((item, index) => {
		if (afterIndex.has(item.key)) return;
		const preceding = beforeItems
			.slice(0, index)
			.reverse()
			.find((x) => afterIndex.has(x.key));
		const order = preceding ? afterIndex.get(preceding.key)! + 0.5 : -0.5;
		ordered.push({ order, entry: addedOrRemoved(item, 'removed', label(item)) });
	});
	const entries = ordered.sort((x, y) => x.order - y.order).map((x) => x.entry);

	return { type: 'entries', changed: entries.length > 0, entries };
}

/**
 * The entry of an item that is only in one of the lists.
 * @param {UmbPropertyValueDiffReferenceModel} item - The item.
 * @param {'added' | 'removed'} kind - Whether the item is only in the second list or only in the first.
 * @param {UmbPropertyValueDiffLabelModel} label - The label of the item.
 * @returns {UmbPropertyValueDiffEntryModel} The entry, showing what the item held.
 */
function addedOrRemoved(
	item: UmbPropertyValueDiffReferenceModel,
	kind: 'added' | 'removed',
	label: UmbPropertyValueDiffLabelModel,
): UmbPropertyValueDiffEntryModel {
	const content: Array<UmbPropertyValueDiffContentLineModel> = item.fields
		.filter((x) => x.value)
		.map((x) => ({ depth: 0, label: x.label, text: x.value }));
	return { key: item.key, kind, path: [], label, properties: [], content };
}

/**
 * Labels items so that two different items never read the same: an item keeps the `id` of its label only when
 * another item of the same name refers to something else.
 * @param {Array<UmbPropertyValueDiffReferenceModel>} items - The items of both lists.
 * @returns {(item: UmbPropertyValueDiffReferenceModel) => UmbPropertyValueDiffLabelModel} The label of an item.
 */
function labeller(
	items: Array<UmbPropertyValueDiffReferenceModel>,
): (item: UmbPropertyValueDiffReferenceModel) => UmbPropertyValueDiffLabelModel {
	const idsByName = new Map<string, Set<string | undefined>>();
	for (const { label } of items) {
		const ids = idsByName.get(label.name) ?? new Set();
		ids.add(label.id);
		idsByName.set(label.name, ids);
	}
	return ({ label }) => {
		if (label.id === undefined || idsByName.get(label.name)!.size > 1) return label;
		return { ...label, id: undefined };
	};
}

/**
 * Compares the fields of an item that is in both lists.
 * @param {UmbPropertyValueDiffReferenceModel} before - The item in the first list.
 * @param {UmbPropertyValueDiffReferenceModel} after - The item in the second list.
 * @returns {Array<UmbPropertyValueDiffPropertyModel>} The fields that changed.
 */
function compareFields(
	before: UmbPropertyValueDiffReferenceModel,
	after: UmbPropertyValueDiffReferenceModel,
): Array<UmbPropertyValueDiffPropertyModel> {
	const aliases = [...new Set([...before.fields.map((x) => x.alias), ...after.fields.map((x) => x.alias)])];
	const properties: Array<UmbPropertyValueDiffPropertyModel> = [];
	for (const alias of aliases) {
		const beforeField = before.fields.find((x) => x.alias === alias);
		const afterField = after.fields.find((x) => x.alias === alias);
		if (comparedValueOf(beforeField) === comparedValueOf(afterField)) continue;
		let beforeText = beforeField?.value ?? '';
		let afterText = afterField?.value ?? '';
		// The shown values are the same where the compared ones differ, for example two items of the same name: the
		// compared values are then shown beside them.
		if (beforeText === afterText) {
			beforeText = withComparedValue(beforeField);
			afterText = withComparedValue(afterField);
		}
		properties.push({ alias, label: (afterField ?? beforeField)!.label, diff: umbTextDiff(beforeText, afterText) });
	}
	return properties;
}

/**
 * What a field is compared by.
 * @param {UmbPropertyValueDiffReferenceFieldModel} [field] - The field.
 * @returns {string} Its compared value, else its shown value.
 */
function comparedValueOf(field: UmbPropertyValueDiffReferenceFieldModel | undefined): string {
	return field?.compareValue ?? field?.value ?? '';
}

/**
 * A field shown with what it is compared by, to tell apart values that read the same.
 * @param {UmbPropertyValueDiffReferenceFieldModel} [field] - The field.
 * @returns {string} The shown value, followed by the compared value.
 */
function withComparedValue(field: UmbPropertyValueDiffReferenceFieldModel | undefined): string {
	if (!field) return '';
	return field.compareValue === undefined ? field.value : `${field.value} (${field.compareValue})`;
}

/**
 * The list with a number added to repeated keys, so that an item picked twice is two items.
 * @param {Array<UmbPropertyValueDiffReferenceModel>} list - The list.
 * @returns {Array<UmbPropertyValueDiffReferenceModel>} The list with unique keys.
 */
function withUniqueKeys(list: Array<UmbPropertyValueDiffReferenceModel>): Array<UmbPropertyValueDiffReferenceModel> {
	const seen = new Map<string, number>();
	return list.map((item) => {
		const count = seen.get(item.key) ?? 0;
		seen.set(item.key, count + 1);
		return count ? { ...item, key: `${item.key}${REPEAT_SEPARATOR}${count}` } : item;
	});
}
