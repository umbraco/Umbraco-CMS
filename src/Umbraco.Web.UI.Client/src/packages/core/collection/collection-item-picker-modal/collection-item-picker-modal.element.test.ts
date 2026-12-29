import { UmbCollectionItemPickerModalElement } from './collection-item-picker-modal.element.js';
import type { UmbCollectionItemPickerModalData } from './types.js';
import { expect } from 'vitest';
import { waitUntil } from '@open-wc/testing-helpers';
import { ignoreResizeObserverLoopErrors } from '@umbraco-cms/internal/test-utils';
import { UmbSelectedEvent } from '@umbraco-cms/backoffice/event';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { ManifestSearchProvider, UmbSearchProvider } from '@umbraco-cms/backoffice/search';

const SEARCH_PROVIDER_ALIAS = 'Umb.Test.CollectionItemPickerModal.SearchProvider';

class UmbTestSearchProvider implements UmbSearchProvider {
	async search() {
		return { data: { items: [], total: 0 } };
	}

	destroy() {}
}

describe('UmbCollectionItemPickerModalElement', () => {
	let element: UmbCollectionItemPickerModalElement;
	let restoreErrorHandler: () => void;

	beforeEach(() => {
		restoreErrorHandler = ignoreResizeObserverLoopErrors();

		umbExtensionsRegistry.register({
			type: 'searchProvider',
			alias: SEARCH_PROVIDER_ALIAS,
			name: 'Test Search Provider',
			api: UmbTestSearchProvider,
		} as ManifestSearchProvider);

		element = new UmbCollectionItemPickerModalElement();
	});

	afterEach(() => {
		element.remove();
		umbExtensionsRegistry.unregister(SEARCH_PROVIDER_ALIAS);
		restoreErrorHandler();
	});

	function getTabs() {
		return element.shadowRoot?.querySelector('uui-tab-group');
	}

	function getPane(id: 'browse' | 'search') {
		return element.shadowRoot?.querySelector<HTMLElement>(`#${id}`);
	}

	async function clickTab(tab: 'browse' | 'search') {
		element.shadowRoot?.querySelector<HTMLElement>(`[data-mark="picker:tab:${tab}"]`)?.click();
		await element.updateComplete;
	}

	async function setup(data?: Partial<UmbCollectionItemPickerModalData>) {
		element.data = {
			collection: { menuAlias: 'Umb.Test.CollectionMenu' },
			...data,
		} as UmbCollectionItemPickerModalData;
		document.body.appendChild(element);
		await element.updateComplete;
	}

	async function setupWithSearch(data?: Partial<UmbCollectionItemPickerModalData>) {
		await setup({ search: { providerAlias: SEARCH_PROVIDER_ALIAS }, ...data });
		await waitUntil(() => !!getTabs(), 'tab group was never rendered');
	}

	describe('without search configured', () => {
		beforeEach(async () => {
			await setup();
		});

		it('renders no tabs', () => {
			expect(getTabs()).to.not.exist;
		});

		it('renders the browse pane', () => {
			expect(getPane('browse')?.hidden).to.be.false;
		});
	});

	describe('with search configured', () => {
		beforeEach(async () => {
			await setupWithSearch();
		});

		it('renders a browse and a search tab', () => {
			expect(getTabs()?.querySelectorAll('uui-tab')).to.have.lengthOf(2);
		});

		it('starts on the browse tab', () => {
			expect(getPane('browse')?.hidden).to.be.false;
			expect(getPane('search')?.hidden).to.be.true;
		});

		it('shows the search pane when the search tab is clicked', async () => {
			await clickTab('search');

			expect(getPane('browse')?.hidden).to.be.true;
			expect(getPane('search')?.hidden).to.be.false;
		});

		it('keeps the collection menu mounted while the search tab is active', async () => {
			const menu = getPane('browse')?.querySelector('umb-collection-menu');

			await clickTab('search');

			expect(getPane('browse')?.querySelector('umb-collection-menu')).to.equal(menu);
		});
	});

	describe('selection', () => {
		beforeEach(async () => {
			await setupWithSearch({ multiple: true });
		});

		it('keeps the selection when switching tabs', async () => {
			expect(element.shadowRoot?.querySelector('#selection-info')).to.not.exist;

			getPane('browse')?.querySelector('umb-collection-menu')?.dispatchEvent(new UmbSelectedEvent('item-1'));
			await element.updateComplete;

			await clickTab('search');
			await clickTab('browse');

			expect(element.shadowRoot?.querySelector('#selection-info')).to.exist;
		});
	});

	describe('with a collection', () => {
		beforeEach(async () => {
			await setup({ collection: { alias: 'Umb.Test.Collection' } });
		});

		const getCollectionConfig = () =>
			(
				element.shadowRoot?.querySelector('umb-collection') as
					| (HTMLElement & { config?: { hideItemActions?: boolean; hideCollectionActions?: boolean } })
					| null
			)?.config;

		it('hides the item actions, as picking is the only action', () => {
			expect(getCollectionConfig()?.hideItemActions === true).to.be.true;
		});

		it('hides the collection actions, so the picker is not left by creating an item', () => {
			expect(getCollectionConfig()?.hideCollectionActions === true).to.be.true;
		});
	});

	describe('with a collection and the deprecated filter', () => {
		const getSelectableFilter = () =>
			(
				element.shadowRoot?.querySelector('umb-collection') as
					| (HTMLElement & {
							config?: { selectionConfiguration?: { selectableFilter?: (item: { unique: string }) => boolean } };
						})
					| null
			)?.config?.selectionConfiguration?.selectableFilter;

		it('prevents picking the items the filter rejects, as a paged collection cannot hide them', async () => {
			await setup({
				collection: { alias: 'Umb.Test.Collection' },
				filter: (item) => item.unique !== 'rejected',
			});

			const selectableFilter = getSelectableFilter();
			expect(selectableFilter?.({ unique: 'rejected' }) === false).to.be.true;
			expect(selectableFilter?.({ unique: 'accepted' }) === true).to.be.true;
		});

		it('also applies the pickable filter', async () => {
			await setup({
				collection: { alias: 'Umb.Test.Collection' },
				filter: (item) => item.unique !== 'rejected',
				pickableFilter: (item) => item.unique !== 'not-pickable',
			});

			const selectableFilter = getSelectableFilter();
			expect(selectableFilter?.({ unique: 'rejected' }) === false).to.be.true;
			expect(selectableFilter?.({ unique: 'not-pickable' }) === false).to.be.true;
			expect(selectableFilter?.({ unique: 'accepted' }) === true).to.be.true;
		});
	});
});
