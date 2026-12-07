import { generateAlias } from './generate-umbraco-alias.function.js';
import { expect } from '@open-wc/testing';

// Comprehensive camelCase coverage lives with toCamelCase; these tests pin
// the public generateAlias contract so a refactor cannot silently change it.
describe('generateAlias', () => {
	it('camelCases a multi-word title', () => {
		expect(generateAlias('My Document Type')).to.equal('myDocumentType');
	});

	it('returns an empty string for empty input', () => {
		expect(generateAlias('')).to.equal('');
	});

	it('is idempotent — applying twice yields the same result', () => {
		const once = generateAlias('My Document Type');
		expect(generateAlias(once)).to.equal(once);
	});

	it('converts accented letters to their base letter', () => {
		expect(generateAlias('Café crème')).to.equal('cafeCreme');
		expect(generateAlias('Straße Łódź')).to.equal('strasseLodz');
	});

	it('applies the same character replacements as the server', () => {
		expect(generateAlias('Ærø Ørsted Åbenrå')).to.equal('aeroeOerstedAabenraa');
		expect(generateAlias('C++ Größe')).to.equal('cplusplusGroesse');
		expect(generateAlias("sauté dans l'espace")).to.equal('sauteDansLespace');
	});

	it('transliterates Cyrillic', () => {
		expect(generateAlias('Привет мир')).to.equal('privetMir');
		expect(generateAlias('Жук')).to.equal('zhuk');
	});

	it('treats an accent typed as a separate combining mark like the precomposed letter', () => {
		expect(generateAlias('cafe\u0301 latte')).to.equal(generateAlias('caf\u00e9 latte'));
	});

	it('removes characters with no ASCII equivalent', () => {
		expect(generateAlias('Hello Γεια 你好 🎈')).to.equal('hello');
		expect(generateAlias('你好')).to.equal('');
	});

	it('removes hyphens and camelCases the words around them', () => {
		expect(generateAlias('my-document-type')).to.equal('myDocumentType');
		expect(generateAlias('-my--alias-')).to.equal('myAlias');
		expect(generateAlias('Long\u2013Form \u2014 Article')).to.equal('longFormArticle');
		expect(generateAlias('-')).to.equal('');
	});

	it('starts with a letter', () => {
		expect(generateAlias('2026 Report')).to.equal('report');
		expect(generateAlias('① Hello')).to.equal('hello');
	});

	it('only contains ASCII letters and digits', () => {
		const alias = generateAlias('Ünïcödé ﬁle ① — (2026) | ∑ & "quotes" ÆØÅ');
		expect(alias).to.match(/^[a-z][A-Za-z0-9]*$/);
	});
});
