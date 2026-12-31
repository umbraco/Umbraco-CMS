import { EXAMPLE_COLLECTION_ALIAS } from '../constants.js';
import { UMB_COLLECTION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/collection';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'collectionView',
		kind: 'ref',
		alias: 'Example.CollectionView.Ref',
		name: 'Example Ref Collection View',
		conditions: [
			{
				alias: UMB_COLLECTION_CONDITION_ALIAS,
				match: EXAMPLE_COLLECTION_ALIAS,
			},
		],
	},
];
