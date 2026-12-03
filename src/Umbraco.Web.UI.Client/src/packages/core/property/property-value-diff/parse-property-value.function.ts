/**
 * A value as an editor works with it: JSON stored as a string is parsed, anything else is returned as it is.
 * @param {unknown} value - The property value.
 * @returns {unknown} The parsed value, or the value itself.
 */
export function umbParsePropertyValue(value: unknown): unknown {
	if (typeof value !== 'string') return value;
	const start = value.trimStart()[0];
	if (start !== '{' && start !== '[') return value;
	try {
		return JSON.parse(value);
	} catch {
		return value;
	}
}
