import type { UmbTemporaryFileStore } from './temporary-file.store.js';
import { UMB_TEMPORARY_FILE_STORE_ALIAS } from './constants.js';
import { UmbContextToken } from '@umbraco-cms/backoffice/context-api';

export const UMB_TEMPORARY_FILE_STORE_CONTEXT = new UmbContextToken<UmbTemporaryFileStore>(
	UMB_TEMPORARY_FILE_STORE_ALIAS,
);
