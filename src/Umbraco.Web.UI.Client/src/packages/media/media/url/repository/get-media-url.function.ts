import type { UmbMediaUrlModel } from './types.js';

/**
 * Gets the URL of a media item's file for a culture, falling back to the URL of the default language's file when the
 * culture has none, or the file doesn't vary by culture.
 * @param {UmbMediaUrlModel | undefined} item - The media URL item
 * @param {string | null} [culture] - The culture to get the URL for
 * @returns {string | undefined} The URL, or undefined when the item has no file
 */
export function umbGetMediaUrl(item: UmbMediaUrlModel | undefined, culture?: string | null): string | undefined {
	if (!item) return undefined;
	return (culture ? item.urls?.find((x) => x.culture === culture)?.url : undefined) ?? item.url;
}
