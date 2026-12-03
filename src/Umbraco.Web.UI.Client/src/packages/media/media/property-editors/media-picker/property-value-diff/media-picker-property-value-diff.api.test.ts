import { mediaPickerEntriesOf } from './media-picker-property-value-diff.api.js';
import { expect } from '@open-wc/testing';

describe('mediaPickerEntriesOf', () => {
	it('reads the picks of a value given as JSON', () => {
		const value = JSON.stringify([{ key: 'k', mediaKey: 'm' }]);
		expect(mediaPickerEntriesOf(value).map((x) => x.mediaKey)).to.deep.equal(['m']);
	});

	it('leaves out empty picks and picks without a media item', () => {
		expect(mediaPickerEntriesOf([null, { key: 'k' }, { key: 'l', mediaKey: 'm' }]).map((x) => x.key)).to.deep.equal([
			'l',
		]);
	});

	it('reads nothing from a value that is not a list', () => {
		expect(mediaPickerEntriesOf('not json')).to.deep.equal([]);
		expect(mediaPickerEntriesOf(undefined)).to.deep.equal([]);
	});
});
