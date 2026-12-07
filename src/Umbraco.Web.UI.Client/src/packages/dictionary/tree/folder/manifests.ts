import { UMB_DICTIONARY_MENU_ITEM_ALIAS } from '../../menu-item/constants.js';
import { manifests as exportManifests } from './entity-actions/export/manifests.js';
import { manifests as moveToManifests } from './entity-actions/move-to/manifests.js';
import { manifests as repositoryManifests } from './repository/manifests.js';
import { manifests as workspaceManifests } from './workspace/manifests.js';
import { UMB_DICTIONARY_FOLDER_REPOSITORY_ALIAS } from './repository/constants.js';
import { UMB_DICTIONARY_FOLDER_ENTITY_TYPE } from './entity.js';
import { UMB_DICTIONARY_FOLDER_WORKSPACE_ALIAS } from './workspace/constants.js';
import { UMB_WORKSPACE_CONDITION_ALIAS } from '@umbraco-cms/backoffice/workspace';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityAction',
		kind: 'folderUpdate',
		alias: 'Umb.EntityAction.Dictionary.Folder.Rename',
		name: 'Rename Dictionary Folder Entity Action',
		forEntityTypes: [UMB_DICTIONARY_FOLDER_ENTITY_TYPE],
		meta: {
			folderRepositoryAlias: UMB_DICTIONARY_FOLDER_REPOSITORY_ALIAS,
		},
	},
	{
		type: 'entityAction',
		kind: 'folderDelete',
		alias: 'Umb.EntityAction.Dictionary.Folder.Delete',
		name: 'Delete Dictionary Folder Entity Action',
		forEntityTypes: [UMB_DICTIONARY_FOLDER_ENTITY_TYPE],
		meta: {
			folderRepositoryAlias: UMB_DICTIONARY_FOLDER_REPOSITORY_ALIAS,
		},
	},
	...exportManifests,
	...moveToManifests,
	{
		type: 'workspaceContext',
		kind: 'menuStructure',
		name: 'Dictionary Folder Menu Structure Workspace Context',
		alias: 'Umb.Context.DictionaryFolder.Menu.Structure',
		api: () => import('../../menu-item/dictionary-menu-structure.context.js'),
		meta: {
			menuItemAlias: UMB_DICTIONARY_MENU_ITEM_ALIAS,
		},
		conditions: [
			{
				alias: UMB_WORKSPACE_CONDITION_ALIAS,
				match: UMB_DICTIONARY_FOLDER_WORKSPACE_ALIAS,
			},
		],
	},
	{
		type: 'workspaceFooterApp',
		kind: 'menuBreadcrumb',
		alias: 'Umb.WorkspaceFooterApp.DictionaryFolder.Breadcrumb',
		name: 'Dictionary Folder Breadcrumb Workspace Footer App',
		conditions: [
			{
				alias: UMB_WORKSPACE_CONDITION_ALIAS,
				match: UMB_DICTIONARY_FOLDER_WORKSPACE_ALIAS,
			},
		],
	},
	...repositoryManifests,
	...workspaceManifests,
];
