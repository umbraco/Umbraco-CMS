import { UMB_DOCUMENT_TYPE_TREE_ITEM_CHILDREN_COLLECTION_ALIAS } from '../constants.js';
import { UMB_DOCUMENT_TYPE_PERMISSION_CREATE } from '../../../../permissions/constants.js';
import { UMB_COLLECTION_ALIAS_CONDITION } from '@umbraco-cms/backoffice/collection';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'collectionAction',
		kind: 'create',
		name: 'Document Type Tree Item Children Collection Create Action',
		alias: 'Umb.CollectionAction.DocumentTypeTreeItemChildren.Create',
		conditions: [
			{ alias: UMB_PERMISSION_CONDITION_ALIAS, allOf: [UMB_DOCUMENT_TYPE_PERMISSION_CREATE] },
			{
				alias: UMB_COLLECTION_ALIAS_CONDITION,
				match: UMB_DOCUMENT_TYPE_TREE_ITEM_CHILDREN_COLLECTION_ALIAS,
			},
		],
	},
];
