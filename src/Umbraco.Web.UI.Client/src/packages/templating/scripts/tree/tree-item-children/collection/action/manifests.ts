import { UMB_SCRIPT_TREE_ITEM_CHILDREN_COLLECTION_ALIAS } from '../constants.js';
import { UMB_SCRIPT_PERMISSION_CREATE } from '../../../../permissions/constants.js';
import { UMB_COLLECTION_ALIAS_CONDITION } from '@umbraco-cms/backoffice/collection';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'collectionAction',
		kind: 'create',
		name: 'Script Tree Item Children Collection Create Action',
		alias: 'Umb.CollectionAction.ScriptTreeItemChildren.Create',
		conditions: [
			{ alias: UMB_COLLECTION_ALIAS_CONDITION, match: UMB_SCRIPT_TREE_ITEM_CHILDREN_COLLECTION_ALIAS },
			{ alias: UMB_PERMISSION_CONDITION_ALIAS, allOf: [UMB_SCRIPT_PERMISSION_CREATE] },
		],
	},
];
