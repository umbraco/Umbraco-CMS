import {
	UMB_MEDIA_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
	UMB_SINGLE_MEDIA_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
} from '../value-type/constants.js';

// The single Media Picker stores the same value as the Media Picker, and is compared alike.
export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'propertyValueDiff',
		name: 'Media Picker Value Diff',
		alias: 'Umb.PropertyValueDiff.MediaPicker',
		api: () => import('./media-picker-property-value-diff.api.js'),
		forEditorAlias: UMB_MEDIA_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
	},
	{
		type: 'propertyValueDiff',
		name: 'Single Media Picker Value Diff',
		alias: 'Umb.PropertyValueDiff.MediaPicker.Single',
		api: () => import('./media-picker-property-value-diff.api.js'),
		forEditorAlias: UMB_SINGLE_MEDIA_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
	},
];
