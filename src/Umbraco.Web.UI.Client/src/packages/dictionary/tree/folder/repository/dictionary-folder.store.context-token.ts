import type { UmbDictionaryFolderStore } from './dictionary-folder.store.js';
import { UmbContextToken } from '@umbraco-cms/backoffice/context-api';

export const UMB_DICTIONARY_FOLDER_STORE_CONTEXT = new UmbContextToken<UmbDictionaryFolderStore>(
	'UmbDictionaryFolderStore',
);
