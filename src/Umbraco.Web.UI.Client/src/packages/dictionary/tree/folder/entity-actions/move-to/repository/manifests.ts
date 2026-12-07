import { UMB_MOVE_DICTIONARY_FOLDER_REPOSITORY_ALIAS } from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'repository',
		alias: UMB_MOVE_DICTIONARY_FOLDER_REPOSITORY_ALIAS,
		name: 'Move Dictionary Folder Repository',
		api: () => import('./dictionary-folder-move.repository.js'),
	},
];
