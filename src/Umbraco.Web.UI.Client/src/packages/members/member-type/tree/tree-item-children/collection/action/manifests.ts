import { UMB_MEMBER_TYPE_TREE_ITEM_CHILDREN_COLLECTION_ALIAS } from '../constants.js';
import { UMB_MEMBER_TYPE_PERMISSION_CREATE } from '../../../../permissions/constants.js';
import { UMB_COLLECTION_ALIAS_CONDITION } from '@umbraco-cms/backoffice/collection';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'collectionAction',
		kind: 'create',
		alias: 'Umb.CollectionAction.MemberTypeTreeItemChildren.Create',
		name: 'Member Type Tree Item Children Collection Create Action',
		conditions: [
			{ alias: UMB_PERMISSION_CONDITION_ALIAS, allOf: [UMB_MEMBER_TYPE_PERMISSION_CREATE] },
			{
				alias: UMB_COLLECTION_ALIAS_CONDITION,
				match: UMB_MEMBER_TYPE_TREE_ITEM_CHILDREN_COLLECTION_ALIAS,
			},
		],
	},
];
