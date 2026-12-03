import { UMB_BLOCK_LIST_PROPERTY_EDITOR_SCHEMA_ALIAS } from '../constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'propertyValueDiff',
		name: 'Block List Value Diff',
		alias: 'Umb.PropertyValueDiff.BlockList',
		api: () => import('./property-value-diff-block-list.api.js'),
		forEditorAlias: UMB_BLOCK_LIST_PROPERTY_EDITOR_SCHEMA_ALIAS,
	},
];
