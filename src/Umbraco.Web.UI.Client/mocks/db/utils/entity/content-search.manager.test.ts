import type { UmbMockDBBase } from '../mock-db-base.js';
import { UmbMockContentSearchManager } from './content-search.manager.js';
import { expect } from '@open-wc/testing';

type TestItem = {
	id: string;
	typeId: string;
	parent: { id: string } | null;
	isTrashed: boolean;
	variants: Array<{ culture: string | null; name: string }>;
};

const PARENT_ID = '00000000-0000-4000-8000-000000000001';

const items: Array<TestItem> = [
	{
		id: PARENT_ID,
		typeId: 'page',
		parent: null,
		isTrashed: false,
		variants: [
			{ culture: 'en-US', name: 'Home' },
			{ culture: 'da-DK', name: 'Forside' },
		],
	},
	{
		id: '00000000-0000-4000-8000-000000000002',
		typeId: 'article',
		parent: { id: PARENT_ID },
		isTrashed: false,
		variants: [{ culture: null, name: 'Home office article' }],
	},
	{
		id: '00000000-0000-4000-8000-000000000003',
		typeId: 'page',
		parent: { id: PARENT_ID },
		isTrashed: true,
		variants: [{ culture: null, name: 'Old home page' }],
	},
];

const createSearch = () =>
	new UmbMockContentSearchManager<TestItem>({ getAll: () => items } as unknown as UmbMockDBBase<TestItem>, {
		getContentTypeId: (item) => item.typeId,
	});

const ids = (result: { items: Array<TestItem> }) => result.items.map((item) => item.id);

describe('UmbMockContentSearchManager.find', () => {
	it('matches the query against variant names, case insensitive', () => {
		const result = createSearch().find({ query: 'HOME' });
		expect(result.total).to.equal(3);
	});

	it('requires every term of the query to match, in any order', () => {
		const search = createSearch();
		expect(ids(search.find({ query: 'home article' }))).to.deep.equal([items[1].id]);
		expect(ids(search.find({ query: 'article home' }))).to.deep.equal([items[1].id]);
		expect(search.find({ query: 'home missing' }).total).to.equal(0);
	});

	it('matches only the item with that id when the query is an id', () => {
		const result = createSearch().find({ query: PARENT_ID.toUpperCase() });
		expect(ids(result)).to.deep.equal([PARENT_ID]);
	});

	it('matches the names of the requested culture and the invariant names only', () => {
		const search = createSearch();
		expect(search.find({ query: 'forside', culture: 'en-US' }).total).to.equal(0);
		expect(search.find({ query: 'forside', culture: 'da-DK' }).total).to.equal(1);
		expect(search.find({ query: 'article', culture: 'da-DK' }).total).to.equal(1);
	});

	it('returns trashed items only when asked for, both when trashed is not given', () => {
		const search = createSearch();
		expect(ids(search.find({ query: 'home', trashed: true }))).to.deep.equal([items[2].id]);
		expect(search.find({ query: 'home', trashed: false }).total).to.equal(2);
		expect(search.find({ query: 'home', trashed: null }).total).to.equal(3);
	});

	it('returns only the direct children of the parent', () => {
		const result = createSearch().find({ query: 'home', parentId: PARENT_ID });
		expect(ids(result)).to.deep.equal([items[1].id, items[2].id]);
	});

	it('returns only items of the allowed content types, and every type when none are given', () => {
		const search = createSearch();
		expect(ids(search.find({ query: 'home', allowedContentTypeIds: ['article'] }))).to.deep.equal([items[1].id]);
		expect(search.find({ query: 'home', allowedContentTypeIds: [] }).total).to.equal(3);
	});

	it('matches every item when there is no query', () => {
		expect(createSearch().find({ query: '' }).total).to.equal(3);
	});

	it('orders the matches before paging them', () => {
		const byNameDescending = (a: TestItem, b: TestItem) => b.variants[0].name.localeCompare(a.variants[0].name);
		const result = createSearch().find({ query: 'home', sort: byNameDescending, take: 1 });
		expect(ids(result)).to.deep.equal([items[2].id]);
	});

	it('pages the matches and reports the total of all matches', () => {
		const result = createSearch().find({ query: 'home', skip: 1, take: 1 });
		expect(ids(result)).to.deep.equal([items[1].id]);
		expect(result.total).to.equal(3);
	});
});
