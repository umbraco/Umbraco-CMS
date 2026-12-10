import { UMB_SCRIPT_FOLDER_ENTITY_TYPE } from '../../entity.js';
import { UMB_SCRIPT_PERMISSION_DELETE } from '../../permissions/constants.js';
import { UMB_DELETE_SCRIPT_FOLDER_ENTITY_ACTION_ALIAS } from './constants.js';
import { UMB_SCRIPT_FOLDER_REPOSITORY_ALIAS } from './repository/index.js';
import { manifests as repositoryManifests } from './repository/manifests.js';
import { manifests as workspaceManifests } from './workspace/manifests.js';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityAction',
		kind: 'folderDelete',
		alias: UMB_DELETE_SCRIPT_FOLDER_ENTITY_ACTION_ALIAS,
		name: 'Delete Script folder',
		forEntityTypes: [UMB_SCRIPT_FOLDER_ENTITY_TYPE],
		meta: {
			folderRepositoryAlias: UMB_SCRIPT_FOLDER_REPOSITORY_ALIAS,
		},
		conditions: [{ alias: UMB_PERMISSION_CONDITION_ALIAS, allOf: [UMB_SCRIPT_PERMISSION_DELETE] }],
	},
	...repositoryManifests,
	...workspaceManifests,
];
