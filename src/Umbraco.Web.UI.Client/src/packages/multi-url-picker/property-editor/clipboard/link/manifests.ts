import { UMB_LINK_CLIPBOARD_ENTRY_VALUE_TYPE } from '../../../clipboard/constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'clipboardCopyPropertyValueTranslator',
		alias: 'Umb.ClipboardCopyPropertyValueTranslator.MultiUrlPickerToLink',
		name: 'Multi URL Picker To Link Clipboard Copy Property Value Translator',
		api: () => import('./copy/url-picker-to-link-copy-translator.js'),
		fromPropertyEditorUi: 'Umb.PropertyEditorUi.MultiUrlPicker',
		toClipboardEntryValueType: UMB_LINK_CLIPBOARD_ENTRY_VALUE_TYPE,
	},
	{
		type: 'clipboardCopyPropertyValueTranslator',
		alias: 'Umb.ClipboardCopyPropertyValueTranslator.SingleUrlPickerToLink',
		name: 'Single URL Picker To Link Clipboard Copy Property Value Translator',
		api: () => import('./copy/url-picker-to-link-copy-translator.js'),
		fromPropertyEditorUi: 'Umb.PropertyEditorUi.UrlPicker.Single',
		toClipboardEntryValueType: UMB_LINK_CLIPBOARD_ENTRY_VALUE_TYPE,
	},
	{
		type: 'clipboardPastePropertyValueTranslator',
		alias: 'Umb.ClipboardPastePropertyValueTranslator.LinkToMultiUrlPicker',
		name: 'Link To Multi URL Picker Clipboard Paste Property Value Translator',
		weight: 1000,
		api: () => import('./paste/link-to-url-picker-paste-translator.js'),
		fromClipboardEntryValueType: UMB_LINK_CLIPBOARD_ENTRY_VALUE_TYPE,
		toPropertyEditorUi: 'Umb.PropertyEditorUi.MultiUrlPicker',
	},
	{
		type: 'clipboardPastePropertyValueTranslator',
		alias: 'Umb.ClipboardPastePropertyValueTranslator.LinkToSingleUrlPicker',
		name: 'Link To Single URL Picker Clipboard Paste Property Value Translator',
		weight: 1000,
		api: () => import('./paste/link-to-url-picker-paste-translator.js'),
		fromClipboardEntryValueType: UMB_LINK_CLIPBOARD_ENTRY_VALUE_TYPE,
		toPropertyEditorUi: 'Umb.PropertyEditorUi.UrlPicker.Single',
	},
];
