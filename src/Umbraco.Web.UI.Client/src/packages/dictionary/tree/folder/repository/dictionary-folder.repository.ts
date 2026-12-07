import { UmbDictionaryFolderServerDataSource } from './dictionary-folder.server.data-source.js';
import { UMB_DICTIONARY_FOLDER_STORE_CONTEXT } from './dictionary-folder.store.context-token.js';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbDetailRepositoryBase } from '@umbraco-cms/backoffice/repository';
import type { UmbFolderModel } from '@umbraco-cms/backoffice/tree';

export class UmbDictionaryFolderRepository extends UmbDetailRepositoryBase<
	UmbFolderModel,
	UmbDictionaryFolderServerDataSource
> {
	constructor(host: UmbControllerHost) {
		super(host, UmbDictionaryFolderServerDataSource, UMB_DICTIONARY_FOLDER_STORE_CONTEXT);
	}
}

export { UmbDictionaryFolderRepository as api };
