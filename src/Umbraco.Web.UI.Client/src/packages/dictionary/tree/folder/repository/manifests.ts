import { UMB_DICTIONARY_FOLDER_REPOSITORY_ALIAS, UMB_DICTIONARY_FOLDER_STORE_ALIAS } from './constants.js';
import { UmbDictionaryFolderStore } from './dictionary-folder.store.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'repository',
		alias: UMB_DICTIONARY_FOLDER_REPOSITORY_ALIAS,
		name: 'Dictionary Folder Repository',
		api: () => import('./dictionary-folder.repository.js'),
	},
	{
		type: 'store',
		alias: UMB_DICTIONARY_FOLDER_STORE_ALIAS,
		name: 'Dictionary Folder Store',
		api: UmbDictionaryFolderStore,
	},
];
