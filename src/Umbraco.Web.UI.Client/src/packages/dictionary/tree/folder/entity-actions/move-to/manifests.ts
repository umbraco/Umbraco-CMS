import { UMB_DICTIONARY_FOLDER_ENTITY_TYPE } from '../../entity.js';
import { UMB_DICTIONARY_TREE_ALIAS, UMB_DICTIONARY_TREE_REPOSITORY_ALIAS } from '../../../constants.js';
import { UMB_MOVE_DICTIONARY_FOLDER_REPOSITORY_ALIAS } from './repository/constants.js';
import { manifests as repositoryManifests } from './repository/manifests.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityAction',
		kind: 'moveTo',
		alias: 'Umb.EntityAction.Dictionary.Folder.MoveTo',
		name: 'Move Dictionary Folder Entity Action',
		forEntityTypes: [UMB_DICTIONARY_FOLDER_ENTITY_TYPE],
		meta: {
			treeRepositoryAlias: UMB_DICTIONARY_TREE_REPOSITORY_ALIAS,
			moveRepositoryAlias: UMB_MOVE_DICTIONARY_FOLDER_REPOSITORY_ALIAS,
			treeAlias: UMB_DICTIONARY_TREE_ALIAS,
			foldersOnly: true,
		},
	},
	...repositoryManifests,
];
