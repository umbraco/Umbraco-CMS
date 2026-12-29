import type { UmbLinkPickerLink } from '../../../../link-picker-modal/types.js';
import type { UmbLinkClipboardEntryValueModel } from '../../../../clipboard/types.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbClipboardCopyPropertyValueTranslator } from '@umbraco-cms/backoffice/clipboard';

export class UmbUrlPickerToLinkClipboardCopyPropertyValueTranslator
	extends UmbControllerBase
	implements UmbClipboardCopyPropertyValueTranslator<Array<UmbLinkPickerLink>, UmbLinkClipboardEntryValueModel>
{
	async translate(propertyValue: Array<UmbLinkPickerLink>): Promise<UmbLinkClipboardEntryValueModel> {
		if (!propertyValue) {
			throw new Error('Property value is missing.');
		}

		return propertyValue.map((link) => ({
			type: link.type ?? null,
			unique: link.unique ?? null,
			name: link.name ?? null,
			url: link.url ?? null,
			queryString: link.queryString ?? null,
			target: link.target ?? null,
			culture: link.culture ?? null,
			icon: link.icon ?? null,
		}));
	}
}

export { UmbUrlPickerToLinkClipboardCopyPropertyValueTranslator as api };
