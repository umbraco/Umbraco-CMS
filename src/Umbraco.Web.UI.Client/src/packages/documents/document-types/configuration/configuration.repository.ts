import { UmbDocumentTypeConfigurationServerDataSource } from './configuration.server.data-source.js';
import type { UmbDocumentTypeCleanupConfigurationModel, UmbDocumentTypeConfigurationModel } from './types.js';
import { UmbRepositoryBase, type UmbRepositoryResponse } from '@umbraco-cms/backoffice/repository';

/**
 * @description - Repository for Document Type configuration.
 * @exports
 * @class UmbDocumentTypeConfigurationRepository
 * @augments UmbRepositoryBase
 */
export class UmbDocumentTypeConfigurationRepository extends UmbRepositoryBase {
	#serverDataSource = new UmbDocumentTypeConfigurationServerDataSource(this);

	/**
	 * Requests the Document Type configuration
	 * @returns {Promise<UmbRepositoryResponse<UmbDocumentTypeConfigurationModel>>} - The document type configuration.
	 * @memberof UmbDocumentTypeConfigurationRepository
	 */
	requestConfiguration(): Promise<UmbRepositoryResponse<UmbDocumentTypeConfigurationModel>> {
		return this.#serverDataSource.getConfiguration();
	}

	/**
	 * Requests the history cleanup settings that a document type inherits, and the ones that configuration or code lock.
	 * @param {string} alias - The alias of the document type.
	 * @returns {Promise<UmbRepositoryResponse<UmbDocumentTypeCleanupConfigurationModel>>} - The cleanup configuration.
	 * @memberof UmbDocumentTypeConfigurationRepository
	 */
	requestCleanupConfiguration(alias: string): Promise<UmbRepositoryResponse<UmbDocumentTypeCleanupConfigurationModel>> {
		return this.#serverDataSource.getCleanupConfiguration(alias);
	}
}
