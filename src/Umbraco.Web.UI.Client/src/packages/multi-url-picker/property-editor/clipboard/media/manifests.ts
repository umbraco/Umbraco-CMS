import { UMB_MEDIA_CLIPBOARD_ENTRY_VALUE_TYPE } from '@umbraco-cms/backoffice/media';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'clipboardCopyPropertyValueTranslator',
		alias: 'Umb.ClipboardCopyPropertyValueTranslator.MultiUrlPickerToMedia',
		name: 'Multi URL Picker To Media Clipboard Copy Property Value Translator',
		api: () => import('./copy/url-picker-to-media-copy-translator.js'),
		fromPropertyEditorUi: 'Umb.PropertyEditorUi.MultiUrlPicker',
		toClipboardEntryValueType: UMB_MEDIA_CLIPBOARD_ENTRY_VALUE_TYPE,
	},
	{
		type: 'clipboardCopyPropertyValueTranslator',
		alias: 'Umb.ClipboardCopyPropertyValueTranslator.SingleUrlPickerToMedia',
		name: 'Single URL Picker To Media Clipboard Copy Property Value Translator',
		api: () => import('./copy/url-picker-to-media-copy-translator.js'),
		fromPropertyEditorUi: 'Umb.PropertyEditorUi.UrlPicker.Single',
		toClipboardEntryValueType: UMB_MEDIA_CLIPBOARD_ENTRY_VALUE_TYPE,
	},
	{
		type: 'clipboardPastePropertyValueTranslator',
		alias: 'Umb.ClipboardPastePropertyValueTranslator.MediaToMultiUrlPicker',
		name: 'Media To Multi URL Picker Clipboard Paste Property Value Translator',
		weight: 900,
		api: () => import('./paste/media-to-url-picker-paste-translator.js'),
		fromClipboardEntryValueType: UMB_MEDIA_CLIPBOARD_ENTRY_VALUE_TYPE,
		toPropertyEditorUi: 'Umb.PropertyEditorUi.MultiUrlPicker',
	},
	{
		type: 'clipboardPastePropertyValueTranslator',
		alias: 'Umb.ClipboardPastePropertyValueTranslator.MediaToSingleUrlPicker',
		name: 'Media To Single URL Picker Clipboard Paste Property Value Translator',
		weight: 900,
		api: () => import('./paste/media-to-url-picker-paste-translator.js'),
		fromClipboardEntryValueType: UMB_MEDIA_CLIPBOARD_ENTRY_VALUE_TYPE,
		toPropertyEditorUi: 'Umb.PropertyEditorUi.UrlPicker.Single',
	},
];
