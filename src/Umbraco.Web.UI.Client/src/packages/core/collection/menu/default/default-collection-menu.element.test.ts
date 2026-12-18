import type { UmbDefaultCollectionMenuElement } from './default-collection-menu.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { UmbArrayState, UmbBasicState, UmbNumberState } from '@umbraco-cms/backoffice/observable-api';
import { UmbApiError } from '@umbraco-cms/backoffice/resources';
import './default-collection-menu.element.js';

class UmbFakeCollectionMenuContext {
	#items = new UmbArrayState<{ unique: string; entityType: string; name: string }>([], (x) => x.unique);
	items = this.#items.asObservable();

	#error = new UmbBasicState<Error | undefined>(undefined);
	error = this.#error.asObservable();

	pagination = {
		currentPage: new UmbNumberState(1).asObservable(),
		totalPages: new UmbNumberState(1).asObservable(),
	};

	filterArgs?: Record<string, unknown>;

	setItems(items: Array<{ unique: string; entityType: string; name: string }>) {
		this.#items.setValue(items);
	}

	setError(error: Error | undefined) {
		this.#error.setValue(error);
	}
}

describe('UmbDefaultCollectionMenuElement', () => {
	let element: UmbDefaultCollectionMenuElement;
	let api: UmbFakeCollectionMenuContext;

	beforeEach(async () => {
		api = new UmbFakeCollectionMenuContext();
		element = await fixture(html`<umb-default-collection-menu></umb-default-collection-menu>`);
		// eslint-disable-next-line @typescript-eslint/no-explicit-any
		element.api = api as any;
		await element.updateComplete;
	});

	const queryErrorText = () => element.shadowRoot?.querySelector('#load-error')?.textContent?.trim();

	it('says the user has no access when loading is forbidden', async () => {
		api.setError(new UmbApiError('Forbidden', 403, null, { title: 'Forbidden', status: 403, type: 'Error' }));
		await element.updateComplete;

		expect(queryErrorText()).to.equal(element.localize.term('collection_loadForbiddenMessage'));
	});

	it('says the items could not be loaded when loading fails for another reason', async () => {
		api.setError(new UmbApiError('Server error', 500, null, { title: 'Server error', status: 500, type: 'Error' }));
		await element.updateComplete;

		expect(queryErrorText()).to.equal(element.localize.term('collection_loadErrorMessage'));
	});

	it('shows no error while loading succeeds', async () => {
		api.setItems([{ unique: '1', entityType: 'test', name: 'Item' }]);
		await element.updateComplete;

		expect(queryErrorText()).to.be.undefined;
	});
});
