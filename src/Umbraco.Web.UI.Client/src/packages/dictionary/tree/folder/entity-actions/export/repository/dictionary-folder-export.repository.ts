import { UmbDictionaryFolderExportServerDataSource } from './dictionary-folder-export.server.data-source.js';
import { UmbRepositoryBase, type UmbRepositoryResponse } from '@umbraco-cms/backoffice/repository';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

export class UmbDictionaryFolderExportRepository extends UmbRepositoryBase {
	#exportSource: UmbDictionaryFolderExportServerDataSource;

	constructor(host: UmbControllerHost) {
		super(host);
		this.#exportSource = new UmbDictionaryFolderExportServerDataSource(host);
	}

	/**
	 * Exports a dictionary folder with its sub folders and dictionary items.
	 * @param {string} unique - The unique identifier of the folder to export.
	 * @returns {Promise<UmbRepositoryResponse<Blob | File>>} The exported folder.
	 */
	async requestExport(unique: string): Promise<UmbRepositoryResponse<Blob | File>> {
		if (!unique) throw new Error('Unique is missing');
		return this.#exportSource.export(unique);
	}
}

export { UmbDictionaryFolderExportRepository as api };
