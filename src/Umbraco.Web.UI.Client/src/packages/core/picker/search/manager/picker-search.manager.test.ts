import { UmbPickerSearchManager } from './picker-search.manager.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UmbApiError, UmbCancelError } from '@umbraco-cms/backoffice/resources';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { Observable } from '@umbraco-cms/backoffice/external/rxjs';
import type { UmbSearchResultItemModel } from '@umbraco-cms/backoffice/search';

@customElement('test-picker-search-manager-host')
class UmbTestControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

const PROVIDER_ALIAS = 'Umb.Test.SearchProvider.PickerSearchManager';

let nextResponse: () => Promise<{ data?: { items: Array<UmbSearchResultItemModel>; total: number }; error?: Error }>;

class UmbTestSearchProvider extends UmbControllerBase {
	search() {
		return nextResponse();
	}
}

const readOnce = <T>(observable: Observable<T>): T => {
	let value!: T;
	observable.subscribe((emitted) => (value = emitted)).unsubscribe();
	return value;
};

// The search is debounced, so wait for it to have been executed.
const searchAndWait = async (manager: UmbPickerSearchManager) => {
	manager.search();
	await aTimeout(400);
};

describe('UmbPickerSearchManager failing to search', () => {
	let manager: UmbPickerSearchManager;

	beforeAll(() => {
		umbExtensionsRegistry.register({
			type: 'searchProvider',
			alias: PROVIDER_ALIAS,
			name: 'Test Search Provider',
			api: UmbTestSearchProvider,
		} as never);
	});

	afterAll(() => {
		umbExtensionsRegistry.unregister(PROVIDER_ALIAS);
	});

	beforeEach(async () => {
		manager = new UmbPickerSearchManager(new UmbTestControllerHostElement());
		manager.setConfig({ providerAlias: PROVIDER_ALIAS });
		await aTimeout(0);
		manager.setQuery({ query: 'test' });
	});

	it('exposes the error of a search that fails', async () => {
		const forbidden = new UmbApiError('Forbidden', 403, null, { title: 'Forbidden', status: 403, type: 'Error' });
		nextResponse = async () => ({ error: forbidden });

		await searchAndWait(manager);

		expect(readOnce(manager.error)).to.equal(forbidden);
		expect(readOnce(manager.searching)).to.be.false;
	});

	it('clears the error once a search succeeds', async () => {
		nextResponse = async () => ({ error: new Error('Server error') });
		await searchAndWait(manager);

		nextResponse = async () => ({ data: { items: [], total: 0 } });
		await searchAndWait(manager);

		expect(readOnce(manager.error)).to.be.undefined;
	});

	it('does not expose a cancelled search as an error', async () => {
		nextResponse = async () => ({ error: new UmbCancelError('Cancelled') });

		await searchAndWait(manager);

		expect(readOnce(manager.error)).to.be.undefined;
		expect(readOnce(manager.searching)).to.be.false;
	});

	it('stops searching when the search provider throws', async () => {
		nextResponse = async () => {
			throw new Error('Provider failure');
		};

		await searchAndWait(manager);

		expect(readOnce(manager.searching)).to.be.false;
		expect(readOnce(manager.error)).to.be.instanceOf(Error);
	});
});
