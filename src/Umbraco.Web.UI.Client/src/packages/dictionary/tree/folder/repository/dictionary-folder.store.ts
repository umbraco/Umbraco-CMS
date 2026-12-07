import { UMB_DICTIONARY_FOLDER_STORE_CONTEXT } from './dictionary-folder.store.context-token.js';
import { UmbDetailStoreBase } from '@umbraco-cms/backoffice/store';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbFolderModel } from '@umbraco-cms/backoffice/tree';

/**
 * @class UmbDictionaryFolderStore
 * @augments {UmbDetailStoreBase}
 * @description - Data Store for Dictionary folders
 */
export class UmbDictionaryFolderStore extends UmbDetailStoreBase<UmbFolderModel> {
	/**
	 * Creates an instance of UmbDictionaryFolderStore.
	 * @param {UmbControllerHost} host - The controller host for this controller to be appended to
	 * @memberof UmbDictionaryFolderStore
	 */
	constructor(host: UmbControllerHost) {
		super(host, UMB_DICTIONARY_FOLDER_STORE_CONTEXT);
	}
}

export { UmbDictionaryFolderStore as api };
