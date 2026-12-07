import { DictionaryService } from '@umbraco-cms/backoffice/external/backend-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { tryExecute } from '@umbraco-cms/backoffice/resources';
import type { UmbDataSourceResponse } from '@umbraco-cms/backoffice/repository';

export class UmbDictionaryFolderExportServerDataSource {
	#host: UmbControllerHost;

	constructor(host: UmbControllerHost) {
		this.#host = host;
	}

	/**
	 * Exports a dictionary folder with its sub folders and dictionary items.
	 * @param {string} unique - The unique identifier of the folder to export.
	 * @returns {Promise<UmbDataSourceResponse<Blob | File>>} The exported folder.
	 */
	async export(unique: string): Promise<UmbDataSourceResponse<Blob | File>> {
		return await tryExecute(this.#host, DictionaryService.getDictionaryFolderByIdExport({ path: { id: unique } }));
	}
}
