import { multiUrlPickerLinksOf } from './multi-url-picker-property-value-diff.api.js';
import { expect } from '@open-wc/testing';

describe('multiUrlPickerLinksOf', () => {
	it('names the target of a stored link by its unique and type', () => {
		const [link] = multiUrlPickerLinksOf(
			JSON.stringify([{ name: 'Fees', udi: 'umb://document/5f9e3a1c0b2d4e6f8a7b9c0d1e2f3a4b' }]),
		);
		expect(link.unique).to.equal('5f9e3a1c-0b2d-4e6f-8a7b-9c0d1e2f3a4b');
		expect(link.type).to.equal('document');
	});

	it('keeps a link whose UDI is malformed, known by its URL', () => {
		const [link] = multiUrlPickerLinksOf([{ name: 'Fees', url: '/fees', udi: 'umb://document/short' }]);
		expect(link.unique).to.be.undefined;
		expect(link.url).to.equal('/fees');
	});

	it('leaves out empty entries', () => {
		expect(multiUrlPickerLinksOf([null, { name: 'Fees', url: '/fees' }]).map((x) => x.name)).to.deep.equal(['Fees']);
	});

	it('reads nothing from a value that is not a list', () => {
		expect(multiUrlPickerLinksOf('not json')).to.deep.equal([]);
		expect(multiUrlPickerLinksOf(undefined)).to.deep.equal([]);
	});
});
