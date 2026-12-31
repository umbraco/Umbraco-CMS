import { ImageCropModeModel as UmbImagingCropMode } from '@umbraco-cms/backoffice/external/backend-api';

export { UmbImagingCropMode };

export interface UmbImagingResizeModel {
	height?: number;
	width?: number;
	mode?: UmbImagingCropMode;
	format?: string;
	/**
	 * The unique of the data type the request originates from, such as a media picker.
	 * Media outside the user's start nodes is only resolved when this data type ignores user start nodes.
	 */
	dataTypeUnique?: string;
	/**
	 * The culture to get the URL for, when the media file varies by culture.
	 * The URL of the default language's file is used when the culture has none.
	 */
	culture?: string | null;
}

/**
 * Generates a cache key from an imaging resize configuration.
 * Used by both the imaging store and the request batcher to ensure consistent keying.
 * @param {UmbImagingResizeModel} model - The resize configuration
 * @returns {string} The cache key
 */
export function generateImagingCacheKey(model?: UmbImagingResizeModel): string {
	return model
		? `${model.width}x${model.height};${model.mode};${model.format};${model.dataTypeUnique};${model.culture}`
		: 'generic';
}

/**
 * @deprecated use `UmbImagingResizeModel` instead
 */
// eslint-disable-next-line @typescript-eslint/no-empty-object-type
export interface UmbImagingModel extends UmbImagingResizeModel {}
