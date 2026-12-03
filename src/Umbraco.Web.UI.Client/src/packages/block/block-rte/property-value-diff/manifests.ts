import { UMB_BLOCK_RTE_PROPERTY_EDITOR_SCHEMA_ALIAS } from '../constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'propertyValueDiff',
		name: 'Block RTE Value Diff',
		alias: 'Umb.PropertyValueDiff.BlockRte',
		api: () => import('./property-value-diff-block-rte.api.js'),
		forEditorAlias: UMB_BLOCK_RTE_PROPERTY_EDITOR_SCHEMA_ALIAS,
	},
];
