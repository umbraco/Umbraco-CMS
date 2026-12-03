import { UMB_CONTENT_PICKER_PROPERTY_EDITOR_VALUE_TYPE } from '../value-type/constants.js';
import {
	UMB_DOCUMENT_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
	UMB_MULTIPLE_DOCUMENT_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
} from '@umbraco-cms/backoffice/document';

// The Document Pickers are registered here rather than in the document package, which this package already depends
// on: all these pickers store references, as UDIs or keys, and are compared alike.
export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'propertyValueDiff',
		name: 'Content Picker Value Diff',
		alias: 'Umb.PropertyValueDiff.ContentPicker',
		api: () => import('./content-picker-property-value-diff.api.js'),
		forEditorAlias: UMB_CONTENT_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
	},
	{
		type: 'propertyValueDiff',
		name: 'Document Picker Value Diff',
		alias: 'Umb.PropertyValueDiff.DocumentPicker',
		api: () => import('./content-picker-property-value-diff.api.js'),
		forEditorAlias: UMB_DOCUMENT_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
	},
	{
		type: 'propertyValueDiff',
		name: 'Multiple Document Picker Value Diff',
		alias: 'Umb.PropertyValueDiff.DocumentPicker.Multiple',
		api: () => import('./content-picker-property-value-diff.api.js'),
		forEditorAlias: UMB_MULTIPLE_DOCUMENT_PICKER_PROPERTY_EDITOR_VALUE_TYPE,
	},
];
