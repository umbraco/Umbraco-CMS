import { UMB_DICTIONARY_FOLDER_EXPORT_REPOSITORY_ALIAS } from '../constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'repository',
		alias: UMB_DICTIONARY_FOLDER_EXPORT_REPOSITORY_ALIAS,
		name: 'Dictionary Folder Export Repository',
		api: () => import('./dictionary-folder-export.repository.js'),
	},
];
