import { UMB_ELEMENT_PERMISSION_PUBLISH, UMB_ELEMENT_PERMISSION_UPDATE } from '../../../permissions/constants.js';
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
		alias: 'Umb.Element.WorkspaceActionMenuItem.SchedulePublishing',
		group: UMB_WORKSPACE_ACTION_MENU_ITEM_GROUP_PUBLISHING,
		name: 'Schedule publishing',
		weight: 20,
		api: () => import('./save-and-schedule.action.js'),
		forWorkspaceActions: 'Umb.WorkspaceAction.Element.SaveAndPublish',
		meta: {
			label: '#buttons_schedulePublish',
			icon: 'icon-globe',
		},
		conditions: [
			{
				alias: UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS,
			},

			{
				alias: UMB_PERMISSION_CONDITION_ALIAS,
				allOf: [UMB_ELEMENT_PERMISSION_UPDATE, UMB_ELEMENT_PERMISSION_PUBLISH],
			},
			{
				alias: UMB_WORKSPACE_ENTITY_IS_NEW_CONDITION_ALIAS,
				match: false,
			},
		],
	},
];
