import type { UmbApi } from '@umbraco-cms/backoffice/extension-api';

export type * from './clipboard-copy-translator.extension.js';

export interface UmbClipboardCopyPropertyValueTranslator<
	PropertyValueModelType = any,
	ClipboardEntryValueType = any,
> extends UmbApi {
	/**
	 * Translates a property value to a clipboard entry value.
	 * @param {PropertyValueModelType} propertyValue - The property value to translate.
	 * @returns {Promise<ClipboardEntryValueType | undefined>} The clipboard entry value, or `undefined` when the property
	 * value holds nothing this translator's clipboard entry value type can represent. The entry is then copied without
	 * a value of that type.
	 */
	translate: (propertyValue: PropertyValueModelType) => Promise<ClipboardEntryValueType | undefined>;
}
