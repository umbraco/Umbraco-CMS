import { umbDiffReferenceLists } from './reference-list-diff.function.js';
import type { UmbPropertyValueDiffReferenceModel } from './types.js';
import { expect } from '@open-wc/testing';

const ref = (key: string, url = `/${key}/`): UmbPropertyValueDiffReferenceModel => ({
	key,
	label: { name: key },
	fields: [{ alias: 'url', label: 'URL', value: url }],
});

describe('umbDiffReferenceLists', () => {
	it('reports no change for the same items', () => {
		const diff = umbDiffReferenceLists([ref('a'), ref('b')], [ref('a'), ref('b')]);
		expect(diff.changed).to.be.false;
		expect(diff.entries).to.have.lengthOf(0);
	});

	it('reports a changed field', () => {
		const diff = umbDiffReferenceLists([ref('a')], [ref('a', '/new/')]);
		expect(diff.entries).to.have.lengthOf(1);
		expect(diff.entries[0].kind).to.equal('changed');
		expect(diff.entries[0].properties.map((x) => x.alias)).to.deep.equal(['url']);
	});

	it('does not move the items after an inserted item', () => {
		const diff = umbDiffReferenceLists([ref('a'), ref('b')], [ref('new'), ref('a'), ref('b')]);
		expect(diff.entries.map((x) => x.kind)).to.deep.equal(['added']);
	});

	it('moves the item taken out of order', () => {
		const diff = umbDiffReferenceLists([ref('a'), ref('b'), ref('c')], [ref('b'), ref('c'), ref('a')]);
		expect(diff.entries.map((x) => [x.kind, x.key])).to.deep.equal([['moved', 'a']]);
		expect(diff.entries[0].move?.from.index).to.equal(0);
		expect(diff.entries[0].move?.to.index).to.equal(2);
	});

	it('places a removed item after the item it followed', () => {
		const diff = umbDiffReferenceLists([ref('a'), ref('gone'), ref('b')], [ref('a', '/a2/'), ref('b', '/b2/')]);
		expect(diff.entries.map((x) => x.key)).to.deep.equal(['a', 'gone', 'b']);
		expect(diff.entries[1].kind).to.equal('removed');
		expect(diff.entries[1].content?.[0]).to.include({ label: 'URL', text: '/gone/' });
	});

	it('reports a changed compared value though the shown value is the same', () => {
		const item = (mediaKey: string): UmbPropertyValueDiffReferenceModel => ({
			key: 'pick',
			label: { name: 'Logo' },
			fields: [{ alias: 'media', label: 'Media', value: 'Logo', compareValue: mediaKey }],
		});
		const diff = umbDiffReferenceLists([item('one')], [item('two')]);
		expect(diff.entries.map((x) => [x.kind, x.properties.map((p) => p.alias)])).to.deep.equal([['changed', ['media']]]);
		const text = (removed: boolean) =>
			diff.entries[0].properties[0].diff.type === 'text'
				? diff.entries[0].properties[0].diff.changes
						.filter((x) => (removed ? !x.added : !x.removed))
						.map((x) => x.value)
						.join('')
				: '';
		expect(text(true)).to.equal('Logo (one)');
		expect(text(false)).to.equal('Logo (two)');
	});

	it('shows the key of items that would read the same', () => {
		const item = (key: string, name: string): UmbPropertyValueDiffReferenceModel => ({
			key,
			label: { name, id: key },
			fields: [],
		});
		const diff = umbDiffReferenceLists([item('one', 'Logo')], [item('two', 'Logo'), item('three', 'Banner')]);
		expect(diff.entries.map((x) => [x.kind, x.label.name, x.label.id])).to.deep.equal([
			['removed', 'Logo', 'one'],
			['added', 'Logo', 'two'],
			['added', 'Banner', undefined],
		]);
	});

	it('does not confuse a repeated key with a key that ends in a number, like a URL with an anchor', () => {
		const diff = umbDiffReferenceLists([ref('/x'), ref('/x#1')], [ref('/x'), ref('/x'), ref('/x#1')]);
		expect(diff.entries.map((x) => x.kind)).to.deep.equal(['added']);
	});

	it('tells apart items with the same key', () => {
		const diff = umbDiffReferenceLists([ref('a')], [ref('a'), ref('a')]);
		expect(diff.entries.map((x) => x.kind)).to.deep.equal(['added']);
	});
});
