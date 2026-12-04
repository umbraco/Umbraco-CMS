import {
	UMB_MULTI_URL_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
	UMB_SINGLE_URL_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
} from '../value-type/constants.js';

// The single URL Picker stores the same value as the Multi URL Picker, and is compared alike.
export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'propertyValueDiff',
		name: 'Multi URL Picker Value Diff',
		alias: 'Umb.PropertyValueDiff.MultiUrlPicker',
		api: () => import('./multi-url-picker-property-value-diff.api.js'),
		forEditorAlias: UMB_MULTI_URL_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
	},
	{
		type: 'propertyValueDiff',
		name: 'Single URL Picker Value Diff',
		alias: 'Umb.PropertyValueDiff.UrlPicker.Single',
		api: () => import('./multi-url-picker-property-value-diff.api.js'),
		forEditorAlias: UMB_SINGLE_URL_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
	},
];
