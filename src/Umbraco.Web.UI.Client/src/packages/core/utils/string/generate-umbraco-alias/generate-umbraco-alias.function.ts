import { toCamelCase } from '../to-camel-case/index.js';
import { UMB_ALIAS_ASCII_REPLACEMENTS, UMB_ALIAS_CHAR_REPLACEMENTS } from './alias-character-replacements.js';

const toAscii = (text: string) =>
	Array.from(text.normalize('NFC'), (character) => {
		character = UMB_ALIAS_CHAR_REPLACEMENTS[character] ?? character;
		if (character.length !== 1 || character.charCodeAt(0) < 128) return character;
		return UMB_ALIAS_ASCII_REPLACEMENTS.get(character) ?? ' ';
	}).join('');

/**
 * @description Generate an alias from a string. The alias is camelCased, contains only ASCII letters and digits, and
 * starts with a letter, so it is a valid identifier in both C# and JavaScript. Characters are converted to ASCII the
 * same way the server does (for example "é" becomes "e", "ø" becomes "oe" and "ж" becomes "zh"); characters with no
 * ASCII equivalent, such as Greek or Chinese, are removed.
 * @param {string} text The text to generate the alias from
 * @returns {string} The alias
 */
export function generateAlias(text: string): string {
	return toCamelCase(toAscii(text).replace(/^[^A-Za-z]+/, ''));
}
