/**
 * Pattern for an alias that the server stores unchanged and that is a valid identifier in both C# and JavaScript:
 * an ASCII letter followed by up to 254 ASCII letters, digits or underscores.
 */
export const UMB_ALIAS_PATTERN = '^[A-Za-z][A-Za-z0-9_]{0,254}$';

const ALIAS_REGEX = new RegExp(UMB_ALIAS_PATTERN);

/**
 * @description Checks whether an alias matches {@link UMB_ALIAS_PATTERN}.
 * @param {string} alias The alias to check
 * @returns {boolean} `true` if the alias is valid
 */
export function isValidAlias(alias: string): boolean {
	return ALIAS_REGEX.test(alias);
}
