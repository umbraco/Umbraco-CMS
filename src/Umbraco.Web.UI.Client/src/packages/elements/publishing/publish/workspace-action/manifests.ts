import { UMB_ELEMENT_WORKSPACE_ALIAS } from '../../../workspace/constants.js';
import { UMB_ELEMENT_PERMISSION_PUBLISH, UMB_ELEMENT_PERMISSION_UPDATE } from '../../../permissions/constants.js';
import { UMB_WORKSPACE_CONDITION_ALIAS } from '@umbraco-cms/backoffice/workspace';
import { UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS } from '@umbraco-cms/backoffice/recycle-bin';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'workspaceAction',
		kind: 'default',
		alias: 'Umb.WorkspaceAction.Element.SaveAndPublish',
		name: 'Save And Publish Element Workspace Action',
		weight: 70,
		api: () => import('./save-and-publish.action.js'),
		meta: {
			label: '#buttons_saveAndPublish',
			look: 'primary',
			color: 'positive',
		},
		conditions: [
			{
				alias: UMB_WORKSPACE_CONDITION_ALIAS,
				match: UMB_ELEMENT_WORKSPACE_ALIAS,
			},
			{
				alias: UMB_PERMISSION_CONDITION_ALIAS,
				allOf: [UMB_ELEMENT_PERMISSION_UPDATE, UMB_ELEMENT_PERMISSION_PUBLISH],
			},
			{
				alias: UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS,
			},
		],
	},
];
