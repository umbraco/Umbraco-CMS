import { UMB_ELEMENT_COLLECTION_ALIAS } from '../constants.js';
import { UMB_ELEMENT_FOLDER_PERMISSION_CREATE, UMB_ELEMENT_PERMISSION_CREATE } from '../../permissions/constants.js';
import { UMB_COLLECTION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/collection';
import { UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS } from '@umbraco-cms/backoffice/recycle-bin';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'collectionAction',
		kind: 'button',
		name: 'Create Element Collection Action',
		alias: 'Umb.CollectionAction.Element.Create',
		element: () => import('./create-element-collection-action.element.js'),
		weight: 100,
		meta: {
			label: '#general_create',
		},
		conditions: [
			{
				alias: UMB_PERMISSION_CONDITION_ALIAS,
				oneOf: [UMB_ELEMENT_PERMISSION_CREATE, UMB_ELEMENT_FOLDER_PERMISSION_CREATE],
			},
			{
				alias: UMB_COLLECTION_CONDITION_ALIAS,
				match: UMB_ELEMENT_COLLECTION_ALIAS,
			},
			{ alias: UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS },
		],
	},
];
