import type { UmbMediaTypeConfigurationModel } from './types.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { MediaTypeService } from '@umbraco-cms/backoffice/external/backend-api';
import type { UmbDataSourceResponse } from '@umbraco-cms/backoffice/repository';
import { tryExecute } from '@umbraco-cms/backoffice/resources';

export class UmbMediaTypeConfigurationServerDataSource extends UmbControllerBase {
	/**
	 * Gets the media type configuration from the server.
	 * @returns {Promise<UmbDataSourceResponse<UmbMediaTypeConfigurationModel>>} - The media type configuration.
	 * @memberof UmbMediaTypeConfigurationServerDataSource
	 */
	async getConfiguration(): Promise<UmbDataSourceResponse<UmbMediaTypeConfigurationModel>> {
		const { data, error } = await tryExecute(this, MediaTypeService.getMediaTypeConfiguration());

		if (data) {
			return { data: { useSegments: data.useSegments, reservedFieldNames: data.reservedFieldNames } };
		}

		return { error };
	}
}
