import { UMB_COLLECTION_CONTEXT } from './collection-default.context-token.js';
import type { UmbCollectionDefaultElement } from './collection-default.element.js';
import type { ManifestCollectionView } from '../view/types.js';
import { expect } from 'vitest';
import { aTimeout, fixture, html } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UmbBasicState, UmbBooleanState, UmbNumberState, UmbObjectState } from '@umbraco-cms/backoffice/observable-api';
import { UmbApiError } from '@umbraco-cms/backoffice/resources';
import './collection-default.element.js';

@customElement('umb-test-load-error-collection-view')
class UmbTestLoadErrorCollectionViewElement extends HTMLElement {}

const view = {
	type: 'collectionView',
	alias: 'Umb.Test.LoadError.CollectionView',
	name: 'Load Error Collection View',
	element: UmbTestLoadErrorCollectionViewElement,
	meta: { label: 'Test', icon: 'icon-list', pathName: 'test' },
} as unknown as ManifestCollectionView;

class UmbFakeCollectionContext {
	#host: HTMLElement;

	constructor(host: HTMLElement) {
		this.#host = host;
	}

	getHostElement() {
		return this.#host;
	}

	view = {
		currentView: new UmbObjectState<ManifestCollectionView | undefined>(view).asObservable(),
		getCurrentView: () => view,
	};

	#loading = new UmbBooleanState(false);
	loading = this.#loading.asObservable();

	#totalItems = new UmbNumberState(0);
	totalItems = this.#totalItems.asObservable();

	#error = new UmbBasicState<Error | undefined>(undefined);
	error = this.#error.asObservable();

	getEmptyLabel = () => 'empty';
	loadCollection = () => {};

	setLoading(value: boolean) {
		this.#loading.setValue(value);
	}

	setTotalItems(value: number) {
		this.#totalItems.setValue(value);
	}

	setError(error: Error | undefined) {
		this.#error.setValue(error);
	}
}

@customElement('umb-test-load-error-collection-host')
// eslint-disable-next-line @typescript-eslint/no-unused-vars
class UmbTestLoadErrorCollectionHostElement extends UmbElementMixin(HTMLElement) {}

describe('UmbCollectionDefaultElement failing to load', () => {
	let element: UmbCollectionDefaultElement;
	let context: UmbFakeCollectionContext;

	const load = async (error?: Error) => {
		context.setLoading(true);
		await aTimeout(0);
		context.setError(error);
		context.setLoading(false);
		await aTimeout(0);
		await element.updateComplete;
	};

	const queryEmptyState = () => element.shadowRoot?.querySelector('#empty-state');

	beforeEach(async () => {
		const host = await fixture<UmbTestLoadErrorCollectionHostElement>(
			html`<umb-test-load-error-collection-host>
				<umb-collection-default></umb-collection-default>
			</umb-test-load-error-collection-host>`,
		);

		context = new UmbFakeCollectionContext(host);
		host.provideContext(UMB_COLLECTION_CONTEXT, context as never);

		element = host.querySelector('umb-collection-default') as UmbCollectionDefaultElement;
	});

	it('says the user has no access when the collection is forbidden', async () => {
		await load(new UmbApiError('Forbidden', 403, null, { title: 'Forbidden', status: 403, type: 'Error' }));

		expect(queryEmptyState()?.textContent?.trim()).to.equal(element.localize.term('collection_loadForbiddenMessage'));
	});

	it('says the collection could not be loaded when the request fails for another reason', async () => {
		await load(new UmbApiError('Server error', 500, null, { title: 'Server error', status: 500, type: 'Error' }));

		expect(queryEmptyState()?.textContent?.trim()).to.equal(element.localize.term('collection_loadErrorMessage'));
	});

	// Booleans keep a failing assertion from serialising the whole toolbar element into its message.
	const hasToolbar = () => element.shadowRoot?.querySelector('umb-collection-toolbar') !== null;

	it('offers no toolbar when the collection is forbidden, as filtering cannot grant access', async () => {
		await load(new UmbApiError('Forbidden', 403, null, { title: 'Forbidden', status: 403, type: 'Error' }));

		expect(hasToolbar()).to.be.false;
	});

	it('keeps the toolbar when the request fails for another reason, so the filter can still be changed', async () => {
		await load(new UmbApiError('Server error', 500, null, { title: 'Server error', status: 500, type: 'Error' }));

		expect(hasToolbar()).to.be.true;
	});

	it('shows the empty label when the collection loads without items', async () => {
		await load();

		expect(queryEmptyState()?.textContent?.trim()).to.equal('empty');
	});

	it('shows the items it already has when a reload fails', async () => {
		context.setTotalItems(1);
		await load(new Error('Server error'));

		expect(queryEmptyState()).to.not.exist;
	});
});

describe('UmbCollectionDefaultElement loading again after its first load', () => {
	let element: UmbCollectionDefaultElement;
	let context: UmbFakeCollectionContext;

	const setLoading = async (value: boolean) => {
		context.setLoading(value);
		await aTimeout(0);
		await element.updateComplete;
	};

	// Booleans keep a failing assertion from serialising the whole element into its message.
	const hasLoadingIndicator = () => element.shadowRoot?.querySelector('#loading-indicator') !== null;
	const hasInitialLoader = () => element.shadowRoot?.querySelector('umb-view-loader') !== null;
	const hasView = () => element.shadowRoot?.querySelector('#view') !== null;
	const isViewBusy = () => element.shadowRoot?.querySelector('#view')?.getAttribute('aria-busy') === 'true';

	beforeEach(async () => {
		const host = await fixture<UmbTestLoadErrorCollectionHostElement>(
			html`<umb-test-load-error-collection-host>
				<umb-collection-default></umb-collection-default>
			</umb-test-load-error-collection-host>`,
		);

		context = new UmbFakeCollectionContext(host);
		host.provideContext(UMB_COLLECTION_CONTEXT, context as never);

		element = host.querySelector('umb-collection-default') as UmbCollectionDefaultElement;

		context.setTotalItems(1);
		await setLoading(true);
		await setLoading(false);
	});

	it('shows only the initial loader during its first load', async () => {
		const host = await fixture<UmbTestLoadErrorCollectionHostElement>(
			html`<umb-test-load-error-collection-host>
				<umb-collection-default></umb-collection-default>
			</umb-test-load-error-collection-host>`,
		);
		const firstLoadContext = new UmbFakeCollectionContext(host);
		host.provideContext(UMB_COLLECTION_CONTEXT, firstLoadContext as never);
		const firstLoadElement = host.querySelector('umb-collection-default') as UmbCollectionDefaultElement;

		firstLoadContext.setLoading(true);
		await aTimeout(0);
		await firstLoadElement.updateComplete;

		expect(firstLoadElement.shadowRoot?.querySelector('umb-view-loader') !== null).to.be.true;
		expect(firstLoadElement.shadowRoot?.querySelector('#loading-indicator') !== null).to.be.false;
	});

	it('shows a loading indicator and keeps the current items while it loads again', async () => {
		await setLoading(true);

		expect(hasLoadingIndicator()).to.be.true;
		expect(isViewBusy()).to.be.true;
		expect(hasView()).to.be.true;
		expect(hasInitialLoader()).to.be.false;
	});

	it('removes the loading indicator once loading again has finished', async () => {
		await setLoading(true);
		await setLoading(false);

		expect(hasLoadingIndicator()).to.be.false;
		expect(isViewBusy()).to.be.false;
	});
});
