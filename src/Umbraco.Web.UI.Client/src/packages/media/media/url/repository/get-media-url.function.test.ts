import { umbGetMediaUrl } from './get-media-url.function.js';
import type { UmbMediaUrlModel } from './types.js';
import { expect } from '@open-wc/testing';

const variantItem: UmbMediaUrlModel = {
	unique: 'media-1',
	url: '/media/en/photo.jpg',
	urls: [
		{ culture: 'en-US', url: '/media/en/photo.jpg' },
		{ culture: 'da-DK', url: '/media/da/foto.jpg' },
	],
};

describe('umbGetMediaUrl', () => {
	it('returns the URL of the file for the culture', () => {
		expect(umbGetMediaUrl(variantItem, 'da-DK')).to.equal('/media/da/foto.jpg');
	});

	it('returns the default URL when the culture has no file', () => {
		expect(umbGetMediaUrl(variantItem, 'de-DE')).to.equal('/media/en/photo.jpg');
	});

	it('returns the default URL without a culture', () => {
		expect(umbGetMediaUrl(variantItem, null)).to.equal('/media/en/photo.jpg');
	});

	it('returns the URL of invariant media for any culture', () => {
		const invariantItem: UmbMediaUrlModel = {
			unique: 'media-2',
			url: '/media/photo.jpg',
			urls: [{ culture: null, url: '/media/photo.jpg' }],
		};

		expect(umbGetMediaUrl(invariantItem, 'da-DK')).to.equal('/media/photo.jpg');
	});

	it('returns undefined for an item without a URL', () => {
		expect(umbGetMediaUrl(undefined, 'da-DK')).to.equal(undefined);
	});
});
