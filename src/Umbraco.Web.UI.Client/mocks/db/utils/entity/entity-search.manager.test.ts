import type { UmbMockDBBase } from '../mock-db-base.js';
import { UmbMockEntitySearchManager } from './entity-search.manager.js';
import { expect } from '@open-wc/testing';

type TestItem = { id: string; name: string };

const items: Array<TestItem> = [
	{ id: '00000000-0000-4000-8000-000000000001', name: 'Home office article' },
	{ id: '00000000-0000-4000-8000-000000000002', name: 'Home' },
];

const createSearch = () =>
	new UmbMockEntitySearchManager<TestItem>({ getAll: () => items } as unknown as UmbMockDBBase<TestItem>, (item) => [
		item.name,
	]);

const ids = (result: { items: Array<TestItem> }) => result.items.map((item) => item.id);

describe('UmbMockEntitySearchManager.find', () => {
	it('matches the whole query as one substring of the searchable text', () => {
		const search = createSearch();
		expect(ids(search.find({ query: 'office article' }))).to.deep.equal([items[0].id]);
		expect(search.find({ query: 'home article' }).total).to.equal(0);
	});
});
