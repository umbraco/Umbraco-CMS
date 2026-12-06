import { expect } from '@open-wc/testing';
import { umbGetVariantDisplayName, umbResolveVariantName } from './resolve-variant-name.function.js';

describe('umbResolveVariantName', () => {
	const variants = [
		{ culture: 'en-US', name: 'English' },
		{ culture: 'da-DK', name: 'Danish' },
		{ culture: 'de-DE', name: '' },
	];

	it('returns the name in the display culture', () => {
		expect(umbResolveVariantName(variants, 'da-DK', 'en-US')).to.equal('Danish');
	});

	it('returns the fallback culture name in parentheses when the display culture has no name', () => {
		expect(umbResolveVariantName(variants, 'de-DE', 'en-US')).to.equal('(English)');
	});

	it('returns any name in parentheses when neither the display nor the fallback culture has a name', () => {
		expect(umbResolveVariantName(variants, 'fr-FR', 'it-IT')).to.equal('(English)');
	});

	it('returns any name in parentheses when the fallback culture has an empty name', () => {
		expect(umbResolveVariantName(variants, 'fr-FR', 'de-DE')).to.equal('(English)');
	});

	it('returns the invariant name regardless of the cultures', () => {
		expect(umbResolveVariantName([{ culture: null, name: 'Invariant' }], 'da-DK', 'en-US')).to.equal('Invariant');
	});

	it('ignores segment variants', () => {
		const segmented = [
			{ culture: 'en-US', segment: 'seg1', name: 'English segment' },
			{ culture: 'en-US', segment: null, name: 'English' },
		];
		expect(umbResolveVariantName(segmented, 'en-US', 'en-US')).to.equal('English');
	});

	it('returns untitled for no variants', () => {
		expect(umbResolveVariantName(undefined, 'en-US', 'en-US')).to.equal('(Untitled)');
		expect(umbResolveVariantName([], 'en-US', 'en-US')).to.equal('(Untitled)');
	});

	it('returns untitled when no variant has a name', () => {
		expect(umbResolveVariantName([{ culture: 'en-US', name: '' }], 'da-DK', 'en-US')).to.equal('(Untitled)');
	});
});

describe('umbGetVariantDisplayName', () => {
	it('prefers the variant, then the fallback variant', () => {
		const variant = { culture: 'da-DK', name: 'Danish' };
		const fallbackVariant = { culture: 'en-US', name: 'English' };
		expect(umbGetVariantDisplayName(variant, fallbackVariant, [variant, fallbackVariant])).to.equal('Danish');
		expect(umbGetVariantDisplayName(undefined, fallbackVariant, [fallbackVariant])).to.equal('(English)');
	});
});
