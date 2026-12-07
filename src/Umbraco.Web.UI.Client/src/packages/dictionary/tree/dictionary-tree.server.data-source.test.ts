import { UmbDictionaryTreeServerDataSource } from './dictionary-tree.server.data-source.js';
import { UMB_DICTIONARY_ENTITY_TYPE, UMB_DICTIONARY_ROOT_ENTITY_TYPE } from '../entity.js';
import { UMB_DICTIONARY_FOLDER_ENTITY_TYPE } from './folder/entity.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { DictionaryService } from '@umbraco-cms/backoffice/external/backend-api';
import type { DictionaryTreeItemResponseModel } from '@umbraco-cms/backoffice/external/backend-api';
import { UmbNotificationContext } from '@umbraco-cms/backoffice/notification';

@customElement('test-dictionary-tree-data-source-host')
class UmbTestDictionaryTreeDataSourceHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbNotificationContext(this);
	}
}

const makeTreeItem = (id: string, overrides: Partial<DictionaryTreeItemResponseModel> = {}): DictionaryTreeItemResponseModel => ({
	id,
	name: `Item ${id}`,
	hasChildren: false,
	parent: null,
	flags: [],
	isFolder: false,
	noAccess: false,
	parentIsFolder: false,
	...overrides,
});

describe('UmbDictionaryTreeServerDataSource', () => {
	let hostElement: UmbTestDictionaryTreeDataSourceHostElement;
	let dataSource: UmbDictionaryTreeServerDataSource;

	const originalGetBatch = DictionaryService.getTreeDictionaryBatch20;

	beforeEach(() => {
		hostElement = new UmbTestDictionaryTreeDataSourceHostElement();
		document.body.appendChild(hostElement);
		dataSource = new UmbDictionaryTreeServerDataSource(hostElement);
	});

	afterEach(() => {
		// eslint-disable-next-line @typescript-eslint/no-explicit-any
		(DictionaryService as any).getTreeDictionaryBatch20 = originalGetBatch;
		dataSource.destroy();
		document.body.innerHTML = '';
	});

	const stubBatch = (items: Array<DictionaryTreeItemResponseModel>) => {
		// eslint-disable-next-line @typescript-eslint/no-explicit-any
		(DictionaryService as any).getTreeDictionaryBatch20 = () => Promise.resolve({ data: { total: items.length, items } });
	};

	describe('getItems', () => {
		it('returns the mapped items of every chunk in the requested order', async () => {
			const uniques = Array.from({ length: 45 }, (_, index) => `item-${index}`);
			// eslint-disable-next-line @typescript-eslint/no-explicit-any
			(DictionaryService as any).getTreeDictionaryBatch20 = (options: { query: { id: Array<string> } }) =>
				Promise.resolve({
					data: { total: options.query.id.length, items: options.query.id.map((id) => makeTreeItem(id)) },
				});

			const { data, error } = await dataSource.getItems({ uniques });

			expect(error).to.be.undefined;
			expect(data?.map((item) => item.unique)).to.deep.equal(uniques);
		});

		it('returns an error when the batch request fails', async () => {
			// eslint-disable-next-line @typescript-eslint/no-explicit-any
			(DictionaryService as any).getTreeDictionaryBatch20 = () => Promise.reject(new Error('Request failed'));

			const { data, error } = await dataSource.getItems({ uniques: ['item-0'] });

			expect(data).to.be.undefined;
			expect(error).to.not.be.undefined;
		});
	});

	describe('mapping', () => {
		it('maps a folder to the dictionary folder entity type', async () => {
			stubBatch([makeTreeItem('folder', { isFolder: true })]);

			const { data } = await dataSource.getItems({ uniques: ['folder'] });

			expect(data?.[0].entityType).to.equal(UMB_DICTIONARY_FOLDER_ENTITY_TYPE);
			expect(data?.[0].isFolder).to.be.true;
		});

		it('maps a dictionary item to the dictionary entity type', async () => {
			stubBatch([makeTreeItem('item')]);

			const { data } = await dataSource.getItems({ uniques: ['item'] });

			expect(data?.[0].entityType).to.equal(UMB_DICTIONARY_ENTITY_TYPE);
			expect(data?.[0].isFolder).to.be.false;
		});

		it('maps the parent of a dictionary item in a folder to the dictionary folder entity type', async () => {
			stubBatch([makeTreeItem('item', { parent: { id: 'folder' }, parentIsFolder: true })]);

			const { data } = await dataSource.getItems({ uniques: ['item'] });

			expect(data?.[0].parent).to.deep.equal({ unique: 'folder', entityType: UMB_DICTIONARY_FOLDER_ENTITY_TYPE });
		});

		it('maps the parent of a dictionary item below a dictionary item to the dictionary entity type', async () => {
			stubBatch([makeTreeItem('item', { parent: { id: 'parent' }, parentIsFolder: false })]);

			const { data } = await dataSource.getItems({ uniques: ['item'] });

			expect(data?.[0].parent).to.deep.equal({ unique: 'parent', entityType: UMB_DICTIONARY_ENTITY_TYPE });
		});

		it('maps the parent of a root dictionary item to the dictionary root entity type', async () => {
			stubBatch([makeTreeItem('item')]);

			const { data } = await dataSource.getItems({ uniques: ['item'] });

			expect(data?.[0].parent).to.deep.equal({ unique: null, entityType: UMB_DICTIONARY_ROOT_ENTITY_TYPE });
		});
	});
});
