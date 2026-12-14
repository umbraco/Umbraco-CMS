import type { UmbLinkPickerLink } from '../../../../link-picker-modal/types.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbClipboardPastePropertyValueTranslator } from '@umbraco-cms/backoffice/clipboard';
import {
	UmbMediaItemRepository,
	UmbMediaUrlRepository,
	type UmbMediaClipboardEntryValueModel,
	type UmbMediaItemModel,
	type UmbMediaUrlModel,
} from '@umbraco-cms/backoffice/media';

export class UmbMediaToUrlPickerClipboardPastePropertyValueTranslator
	extends UmbControllerBase
	implements UmbClipboardPastePropertyValueTranslator<UmbMediaClipboardEntryValueModel, Array<UmbLinkPickerLink>>
{
	async translate(value: UmbMediaClipboardEntryValueModel): Promise<Array<UmbLinkPickerLink>> {
		if (!value) {
			throw new Error('Value is missing.');
		}

		const uniques = value.map((item) => item.unique);
		if (!uniques.length) return [];

		// A link stores the name and URL it is shown with; a media reference carries neither.
		const [{ data: items = [] }, { data: urls = [] }] = await Promise.all([
			new UmbMediaItemRepository(this).requestItems(uniques),
			new UmbMediaUrlRepository(this).requestItems(uniques),
		]);

		return uniques.map((unique) =>
			this.#toLink(
				unique,
				items.find((item) => item.unique === unique),
				urls.find((url) => url.unique === unique),
			),
		);
	}

	#toLink(unique: string, item?: UmbMediaItemModel, url?: UmbMediaUrlModel): UmbLinkPickerLink {
		return {
			type: 'media',
			unique,
			name: item?.variants[0]?.name ?? null,
			url: url?.url ?? null,
			icon: item?.mediaType.icon ?? null,
			queryString: null,
			target: null,
		};
	}

	async isCompatibleValue(): Promise<boolean> {
		return true;
	}
}

export { UmbMediaToUrlPickerClipboardPastePropertyValueTranslator as api };
