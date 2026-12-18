import { documentItemCache } from '../../item/repository/document-item.server.cache.js';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import {
	DocumentVersionService,
	type DocumentVersionResponseModel,
	type PagedDocumentVersionItemResponseModel,
} from '@umbraco-cms/backoffice/external/backend-api';
import { tryExecute } from '@umbraco-cms/backoffice/resources';
import type { UmbDataSourceResponse } from '@umbraco-cms/backoffice/repository';

/**
 * A data source for the Rollback that fetches data from the server
 * @class UmbRollbackServerDataSource
 */
export class UmbRollbackServerDataSource {
	#host: UmbControllerHost;

	/**
	 * Creates an instance of UmbRollbackServerDataSource.
	 * @param {UmbControllerHost} host - The controller host for this controller to be appended to
	 * @memberof UmbRollbackServerDataSource
	 */
	constructor(host: UmbControllerHost) {
		this.#host = host;
	}

	/**
	 * Get a list of versions for a document
	 * @param {string} id - The document unique identifier.
	 * @param {string} [culture] - The culture to get versions for.
	 * @param {number} [skip] - The number of versions to skip.
	 * @param {number} [take] - The number of versions to return.
	 * @returns {Promise<UmbDataSourceResponse<PagedDocumentVersionItemResponseModel>>} The versions for the document.
	 * @memberof UmbRollbackServerDataSource
	 */
	getVersionsByDocumentId(
		id: string,
		culture?: string,
		skip?: number,
		take?: number,
	): Promise<UmbDataSourceResponse<PagedDocumentVersionItemResponseModel>> {
		return tryExecute(
			this.#host,
			DocumentVersionService.getDocumentVersion({ query: { documentId: id, culture, skip, take } }),
		);
	}

	/**
	 * Get a specific version by id
	 * @param {string} versionId - The version unique identifier.
	 * @returns {Promise<UmbDataSourceResponse<DocumentVersionResponseModel>>} The requested version.
	 * @memberof UmbRollbackServerDataSource
	 */
	getVersionById(versionId: string): Promise<UmbDataSourceResponse<DocumentVersionResponseModel>> {
		return tryExecute(this.#host, DocumentVersionService.getDocumentVersionById({ path: { id: versionId } }));
	}

	setPreventCleanup(versionId: string, preventCleanup: boolean) {
		return tryExecute(
			this.#host,
			DocumentVersionService.putDocumentVersionByIdPreventCleanup({
				path: { id: versionId },
				query: { preventCleanup },
			}),
		);
	}

	/**
	 * Roll a document back to a version
	 * @param {string} versionId - The version unique identifier.
	 * @param {string} [culture] - The culture to roll back.
	 * @param {string} [documentUnique] - The unique of the document the version belongs to. When omitted, it is read from the version.
	 * @returns {Promise<UmbDataSourceResponse>} The result of the rollback.
	 * @memberof UmbRollbackServerDataSource
	 */
	async rollback(versionId: string, culture?: string, documentUnique?: string) {
		// The server event that invalidates the cached item can arrive after the response, so the item is removed
		// here. The rollback is addressed by version, so without the document unique the version is read first to
		// find the document it belongs to. That read only serves the cache, so a failure is not reported.
		const unique = documentUnique ?? (await this.#requestDocumentUniqueOfVersion(versionId));

		const result = await tryExecute(
			this.#host,
			DocumentVersionService.postDocumentVersionByIdRollback({ path: { id: versionId }, query: { culture } }),
		);
		if (!result.error && unique) {
			documentItemCache.delete(unique);
		}
		return result;
	}

	async #requestDocumentUniqueOfVersion(versionId: string) {
		const { data } = await tryExecute(
			this.#host,
			DocumentVersionService.getDocumentVersionById({ path: { id: versionId } }),
			{ disableNotifications: true },
		);
		return data?.document?.id;
	}
}
