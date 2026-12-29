import type { UmbLinkPickerLink } from '../../../../link-picker-modal/types.js';
import type { UmbLinkClipboardEntryValueModel } from '../../../../clipboard/types.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbClipboardPastePropertyValueTranslator } from '@umbraco-cms/backoffice/clipboard';
import type { UmbPropertyEditorConfig } from '@umbraco-cms/backoffice/property-editor';

export class UmbLinkToUrlPickerClipboardPastePropertyValueTranslator
	extends UmbControllerBase
	implements
		UmbClipboardPastePropertyValueTranslator<
			UmbLinkClipboardEntryValueModel,
			Array<UmbLinkPickerLink>,
			UmbPropertyEditorConfig | undefined
		>
{
	async translate(
		value: UmbLinkClipboardEntryValueModel,
		config: UmbPropertyEditorConfig | undefined,
	): Promise<Array<UmbLinkPickerLink>> {
		if (!value) {
			throw new Error('Value is missing.');
		}

		const allowsQueryString = this.#configValue<boolean>(config, 'hideAnchor') !== true;
		const allowsCulture = this.#configValue<boolean>(config, 'allowCultureSpecificDocumentLinks') === true;

		return value.map((link) => ({
			type: link.type,
			unique: link.unique,
			name: link.name,
			url: link.url,
			queryString: allowsQueryString ? link.queryString : null,
			target: link.target,
			culture: allowsCulture ? link.culture : null,
			icon: link.icon,
		}));
	}

	async isCompatibleValue(): Promise<boolean> {
		return true;
	}

	#configValue<ValueType>(config: UmbPropertyEditorConfig | undefined, alias: string): ValueType | undefined {
		return config?.find((property) => property.alias === alias)?.value as ValueType | undefined;
	}
}

export { UmbLinkToUrlPickerClipboardPastePropertyValueTranslator as api };
