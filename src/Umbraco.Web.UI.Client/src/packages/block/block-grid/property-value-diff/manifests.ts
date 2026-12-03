import { UMB_BLOCK_GRID_PROPERTY_EDITOR_SCHEMA_ALIAS } from '../constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'propertyValueDiff',
		name: 'Block Grid Value Diff',
		alias: 'Umb.PropertyValueDiff.BlockGrid',
		api: () => import('./property-value-diff-block-grid.api.js'),
		forEditorAlias: UMB_BLOCK_GRID_PROPERTY_EDITOR_SCHEMA_ALIAS,
	},
];
