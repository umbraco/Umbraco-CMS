import { UmbMediaTypeConfigurationServerDataSource } from './configuration.server.data-source.js';
import type { UmbMediaTypeConfigurationModel } from './types.js';
import { UmbRepositoryBase, type UmbRepositoryResponse } from '@umbraco-cms/backoffice/repository';

/**
 * @description - Repository for Media Type configuration.
 * @class UmbMediaTypeConfigurationRepository
 * @augments UmbRepositoryBase
 */
export class UmbMediaTypeConfigurationRepository extends UmbRepositoryBase {
	readonly #serverDataSource = new UmbMediaTypeConfigurationServerDataSource(this);

	/**
	 * Requests the Media Type configuration
	 * @returns {Promise<UmbRepositoryResponse<UmbMediaTypeConfigurationModel>>} - The media type configuration.
	 * @memberof UmbMediaTypeConfigurationRepository
	 */
	requestConfiguration(): Promise<UmbRepositoryResponse<UmbMediaTypeConfigurationModel>> {
		return this.#serverDataSource.getConfiguration();
	}
}
