import { UMB_TEMPORARY_FILE_STORE_ALIAS } from './constants.js';
import { UmbTemporaryFileStore } from './temporary-file.store.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'store',
		alias: UMB_TEMPORARY_FILE_STORE_ALIAS,
		name: 'Temporary File Store',
		api: UmbTemporaryFileStore,
	},
];
