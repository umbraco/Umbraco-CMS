import { generateAlias } from './generate-umbraco-alias.function.js';
import { isValidAlias } from './is-valid-alias.function.js';
import { expect } from '@open-wc/testing';

describe('isValidAlias', () => {
	it('accepts ASCII letters, digits and underscores after a leading letter', () => {
		expect(isValidAlias('a')).to.be.true;
		expect(isValidAlias('myDocumentType')).to.be.true;
		expect(isValidAlias('Heading2')).to.be.true;
		expect(isValidAlias('my_alias_')).to.be.true;
	});

	it('rejects an empty alias', () => {
		expect(isValidAlias('')).to.be.false;
	});

	it('rejects an alias that does not start with a letter', () => {
		expect(isValidAlias('2heading')).to.be.false;
		expect(isValidAlias('_alias')).to.be.false;
	});

	it('rejects characters that are not valid in a C# or JavaScript identifier', () => {
		expect(isValidAlias('my alias')).to.be.false;
		expect(isValidAlias('my.alias')).to.be.false;
		expect(isValidAlias('$alias')).to.be.false;
	});

	it('rejects a hyphen anywhere in the alias', () => {
		expect(isValidAlias('my-alias')).to.be.false;
		expect(isValidAlias('-myAlias')).to.be.false;
		expect(isValidAlias('myAlias-')).to.be.false;
		expect(isValidAlias('my--alias')).to.be.false;
		expect(isValidAlias('-')).to.be.false;
	});

	it('rejects other dash characters', () => {
		expect(isValidAlias('my\u2013alias')).to.be.false;
		expect(isValidAlias('my\u2014alias')).to.be.false;
		expect(isValidAlias('my\u2212alias')).to.be.false;
	});

	it('rejects non-ASCII letters', () => {
		expect(isValidAlias('café')).to.be.false;
		expect(isValidAlias('привет')).to.be.false;
	});

	it('rejects an alias longer than 255 characters', () => {
		expect(isValidAlias('a'.repeat(255))).to.be.true;
		expect(isValidAlias('a'.repeat(256))).to.be.false;
	});

	it('accepts every non-empty alias produced by generateAlias', () => {
		for (const name of ['My Document Type', 'Ærø Ørsted', 'Привет мир', '2026 Report', 'C++ & C#', 'ﬁle ①']) {
			expect(isValidAlias(generateAlias(name)), name).to.be.true;
		}
	});
});
