import type { UmbImagingResizeModel } from './types.js';
import { ImagingService, type MediaUrlInfoResponseModel } from '@umbraco-cms/backoffice/external/backend-api';
import { umbGetMediaUrl, type UmbMediaUrlModel } from '@umbraco-cms/backoffice/media';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { tryExecute } from '@umbraco-cms/backoffice/resources';

/**
 * A data source for the Imaging Service that resizes a media item from the server
 * @class UmbImagingServerDataSource
 */
export class UmbImagingServerDataSource {
	#host: UmbControllerHost;

	/**
	 * Creates an instance of UmbImagingServerDataSource.
	 * @param {UmbControllerHost} host - The controller host for this controller to be appended to
	 * @memberof UmbImagingServerDataSource
	 */
	constructor(host: UmbControllerHost) {
		this.#host = host;
	}

	/**
	 * Fetches the URL for the given media items as resized images
	 * @param {Array<string>} uniques The unique identifiers of the media items.
	 * @param {UmbImagingResizeModel} [imagingModel] The resizing options to apply.
	 * @memberof UmbImagingServerDataSource
	 */
	async getItems(uniques: Array<string>, imagingModel?: UmbImagingResizeModel) {
		if (!uniques.length) throw new Error('Uniques are missing');

		const { dataTypeUnique, culture, ...resizeModel } = imagingModel ?? {};

		const { data, error } = await tryExecute(
			this.#host,
			ImagingService.getImagingResizeUrls({ query: { id: uniques, ...resizeModel, dataTypeId: dataTypeUnique } }),
		);

		if (data) {
			const items = data.map((item) => this.#mapper(item, culture));
			return { data: items };
		}

		return { error };
	}

	#mapper(item: MediaUrlInfoResponseModel, culture: string | null | undefined): UmbMediaUrlModel {
		const urls = item.urlInfos.map((urlInfo) => ({ culture: urlInfo.culture, url: urlInfo.url ?? undefined }));
		return {
			unique: item.id,
			url: umbGetMediaUrl({ unique: item.id, url: urls[0]?.url, urls }, culture),
		};
	}
}
