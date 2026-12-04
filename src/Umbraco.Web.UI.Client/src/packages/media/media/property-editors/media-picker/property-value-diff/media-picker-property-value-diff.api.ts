import type { UmbMediaPickerValueModel } from '../../types.js';
import { UmbMediaItemRepository } from '../../../repository/item/media-item.repository.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { UmbLocalizationController } from '@umbraco-cms/backoffice/localization-api';
import {
	umbDiffReferenceLists,
	umbParsePropertyValue,
	type UmbPropertyValueDiffApi,
	type UmbPropertyValueDiffArgs,
	type UmbPropertyValueDiffModel,
	type UmbPropertyValueDiffReferenceModel,
} from '@umbraco-cms/backoffice/property';

type UmbMediaPickerEntry = UmbMediaPickerValueModel[number];
type UmbMediaPickerCrop = NonNullable<UmbMediaPickerEntry['crops']>[number];

/**
 * Compares two Media Picker values pick by pick, naming each pick after its media item.
 */
export class UmbMediaPickerPropertyValueDiffApi
	extends UmbControllerBase
	implements UmbPropertyValueDiffApi<UmbMediaPickerValueModel>
{
	#localize = new UmbLocalizationController(this);
	#media = new UmbMediaItemRepository(this);

	async diff(args: UmbPropertyValueDiffArgs<UmbMediaPickerValueModel>): Promise<UmbPropertyValueDiffModel> {
		const before = mediaPickerEntriesOf(args.before);
		const after = mediaPickerEntriesOf(args.after);
		const names = await this.#names([...before, ...after]);
		return umbDiffReferenceLists(
			before.map((entry) => this.#reference(entry, names)),
			after.map((entry) => this.#reference(entry, names)),
		);
	}

	async toText(value: UmbMediaPickerValueModel | undefined): Promise<string> {
		const entries = mediaPickerEntriesOf(value);
		const names = await this.#names(entries);
		return entries.map((entry) => this.#nameOf(entry, names)).join(', ');
	}

	#reference(entry: UmbMediaPickerEntry, names: Map<string, string>): UmbPropertyValueDiffReferenceModel {
		const name = this.#nameOf(entry, names);
		const focalPoint = entry.focalPoint
			? `${formatCoordinate(entry.focalPoint.left)}, ${formatCoordinate(entry.focalPoint.top)}`
			: '';
		const crops = (entry.crops ?? [])
			.map(cropText)
			.filter((x) => x)
			.join('\n');
		return {
			key: entry.key ?? entry.mediaKey,
			label: { name, id: entry.mediaKey },
			fields: [
				// Compared by media item, so that picking another item of the same name is still a change.
				{ alias: 'media', label: this.#localize.term('general_media'), value: name, compareValue: entry.mediaKey },
				{ alias: 'focalPoint', label: this.#localize.term('general_focalPoint'), value: focalPoint },
				{ alias: 'crops', label: this.#localize.term('propertyValueDiff_crops'), value: crops },
			],
		};
	}

	#nameOf(entry: UmbMediaPickerEntry, names: Map<string, string>): string {
		return names.get(entry.mediaKey) ?? this.#localize.term('propertyValueDiff_unknownItem');
	}

	async #names(entries: Array<UmbMediaPickerEntry>): Promise<Map<string, string>> {
		const uniques = [...new Set(entries.map((x) => x.mediaKey))];
		const names = new Map<string, string>();
		if (!uniques.length) return names;
		const { data } = await this.#media.requestItems(uniques);
		for (const item of data ?? []) if (item.name) names.set(item.unique, item.name);
		return names;
	}
}

/**
 * The picks of a Media Picker value, given as an array or as JSON. Exported for tests.
 * @param {unknown} value - The value.
 * @returns {Array<UmbMediaPickerEntry>} The picks.
 */
export function mediaPickerEntriesOf(value: unknown): Array<UmbMediaPickerEntry> {
	const parsed = umbParsePropertyValue(value);
	return Array.isArray(parsed) ? parsed.filter((x) => typeof x?.mediaKey === 'string' && x.mediaKey) : [];
}

/**
 * A crop as a reader can compare it: its alias and corners, rounded.
 * @param {UmbMediaPickerCrop} crop - The crop.
 * @returns {string} The crop, or nothing when it is not set.
 */
function cropText(crop: UmbMediaPickerCrop): string {
	const c = crop?.coordinates;
	if (!c) return '';
	return `${crop.alias}: ${[c.x1, c.y1, c.x2, c.y2].map(formatCoordinate).join(', ')}`;
}

/**
 * A coordinate rounded to three decimals, so that changes too small to see do not read as changes.
 * @param {number} value - The coordinate.
 * @returns {string} The coordinate as text.
 */
function formatCoordinate(value: number): string {
	return String(Math.round(Number(value) * 1000) / 1000);
}

export { UmbMediaPickerPropertyValueDiffApi as api };
