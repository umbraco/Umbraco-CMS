/**
 * The text a value is compared as when its editor has no comparison of its own.
 * @param {unknown} value - The property value.
 * @returns {string} The value as text.
 */
export function umbPropertyValueToText(value: unknown): string {
	if (value === undefined || value === null) return '';
	if (typeof value === 'string') return value;
	return JSON.stringify(value).replace(/^['"]|['"]$/g, '');
}
