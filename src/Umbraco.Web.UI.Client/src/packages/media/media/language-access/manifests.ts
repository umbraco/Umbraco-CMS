import { UMB_MEDIA_WORKSPACE_ALIAS } from '../workspace/constants.js';
import { UMB_WORKSPACE_CONDITION_ALIAS } from '@umbraco-cms/backoffice/workspace';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'workspaceContext',
		kind: 'contentLanguageAccess',
		name: 'Media Language Access Workspace Context',
		alias: 'Umb.WorkspaceContext.MediaLanguageAccess',
		conditions: [
			{
				alias: UMB_WORKSPACE_CONDITION_ALIAS,
				match: UMB_MEDIA_WORKSPACE_ALIAS,
			},
		],
	},
];
