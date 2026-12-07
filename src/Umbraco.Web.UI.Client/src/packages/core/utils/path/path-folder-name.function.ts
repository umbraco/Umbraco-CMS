import { UmbDeprecation } from '../deprecation/index.js';
import { toCamelCase } from '../string/index.js';

/**
 * Converts a folder name to a camel-cased path segment.
 * @param {string} folderName - The folder name to convert.
 * @returns {string} The camel-cased folder name.
 * @deprecated Deprecated since v17. Use `toCamelCase` from `@umbraco-cms/backoffice/utils` instead. Scheduled for removal in Umbraco 19.
 */
export function pathFolderName(folderName: string): string {
	new UmbDeprecation({
		deprecated: 'The "pathFolderName" function is deprecated.',
		removeInVersion: '21.0.0',
		solution: 'Use the "toCamelCase" function from "@umbraco-cms/backoffice/utils" instead.',
	}).warn();
	return toCamelCase(folderName);
}
