import { pickedReferencesOf } from './content-picker-property-value-diff.api.js';
import { expect } from '@open-wc/testing';

const GUID = '5f9e3a1c-0b2d-4e6f-8a7b-9c0d1e2f3a4b';
const UDI = 'umb://document/5f9e3a1c0b2d4e6f8a7b9c0d1e2f3a4b';

describe('pickedReferencesOf', () => {
	it('reads the references the editor works with', () => {
		expect(pickedReferencesOf([{ type: 'media', unique: GUID }])).to.deep.equal([{ type: 'media', unique: GUID }]);
	});

	it('reads a comma separated list of UDIs, as stored', () => {
		expect(pickedReferencesOf(`${UDI}, umb://media/00000000000000000000000000000001`)).to.deep.equal([
			{ type: 'document', unique: GUID },
			{ type: 'media', unique: '00000000-0000-0000-0000-000000000001' },
		]);
	});

	it('reads a JSON array of UDIs', () => {
		expect(pickedReferencesOf(JSON.stringify([UDI]))).to.deep.equal([{ type: 'document', unique: GUID }]);
	});

	it('leaves out malformed UDIs, UDIs of other kinds of items and empty picks', () => {
		expect(
			pickedReferencesOf(['umb://document/short', 'umb://element/x', '', null, { type: 'document' }]),
		).to.deep.equal([]);
	});

	it('reads nothing from no value', () => {
		expect(pickedReferencesOf(undefined)).to.deep.equal([]);
		expect(pickedReferencesOf('')).to.deep.equal([]);
	});
});
