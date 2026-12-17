import { UMB_ELEMENT_PERMISSION_UNPUBLISH, UMB_ELEMENT_PERMISSION_UPDATE } from '../../../permissions/constants.js';
import {
	UMB_WORKSPACE_ACTION_MENU_ITEM_GROUP_PUBLISHING,
	UMB_WORKSPACE_ENTITY_IS_NEW_CONDITION_ALIAS,
} from '@umbraco-cms/backoffice/workspace';
import { UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS } from '@umbraco-cms/backoffice/recycle-bin';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'workspaceActionMenuItem',
		kind: 'default',
		alias: 'Umb.Element.WorkspaceActionMenuItem.Unpublish',
		group: UMB_WORKSPACE_ACTION_MENU_ITEM_GROUP_PUBLISHING,
		separatorBefore: true,
		name: 'Unpublish Element',
		weight: 0,
		api: () => import('./unpublish.action.js'),
		forWorkspaceActions: 'Umb.WorkspaceAction.Element.SaveAndPublish',
		meta: {
			label: '#actions_unpublish',
			icon: 'icon-globe',
		},
		conditions: [
			{
				alias: UMB_PERMISSION_CONDITION_ALIAS,
				allOf: [UMB_ELEMENT_PERMISSION_UPDATE, UMB_ELEMENT_PERMISSION_UNPUBLISH],
			},
			{
				alias: UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS,
			},
			{
				alias: UMB_WORKSPACE_ENTITY_IS_NEW_CONDITION_ALIAS,
				match: false,
			},
		],
	},
];
