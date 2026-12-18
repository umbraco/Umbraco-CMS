import type { UmbLinkPickerLink } from '../../../../link-picker-modal/types.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbClipboardCopyPropertyValueTranslator } from '@umbraco-cms/backoffice/clipboard';
import type { UmbMediaClipboardEntryValueModel } from '@umbraco-cms/backoffice/media';

export class UmbUrlPickerToMediaClipboardCopyPropertyValueTranslator
	extends UmbControllerBase
	implements UmbClipboardCopyPropertyValueTranslator<Array<UmbLinkPickerLink>, UmbMediaClipboardEntryValueModel>
{
	async translate(propertyValue: Array<UmbLinkPickerLink>): Promise<UmbMediaClipboardEntryValueModel | undefined> {
		if (!propertyValue) {
			throw new Error('Property value is missing.');
		}

		const media = propertyValue
			.filter((link) => link.type === 'media' && link.unique)
			.map((link) => ({ unique: link.unique! }));

		return media.length ? media : undefined;
	}
}

export { UmbUrlPickerToMediaClipboardCopyPropertyValueTranslator as api };
