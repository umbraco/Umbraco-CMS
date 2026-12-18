import { useMockHandlers, resetMockHandlers } from '../../../../../../mocks/index.js';
import { UmbMediaTreeStore } from '../../tree/media-tree.store.js';
import type { UmbMediaPickerModalElement } from './media-picker-modal.element.js';
import { expect } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import type { UUIInputElement } from '@umbraco-cms/backoffice/external/uui';
import './media-picker-modal.element.js';

const { http, HttpResponse } = window.MockServiceWorker;

@customElement('umb-test-media-picker-modal-host')
class UmbTestMediaPickerModalHostElement extends UmbElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbMediaTreeStore(this);
	}
}

// Shaped like the problem details the backoffice's API interceptor turns every error response into.
const failWith = (status: number) => () => HttpResponse.json({ status, title: 'Error', type: 'Error' }, { status });

describe('UmbMediaPickerModalElement failing to load', () => {
	afterEach(() => resetMockHandlers());

	const render = async () => {
		const host = await fixture<UmbTestMediaPickerModalHostElement>(
			html`<umb-test-media-picker-modal-host
				><umb-media-picker-modal></umb-media-picker-modal
			></umb-test-media-picker-modal-host>`,
		);
		return host.querySelector('umb-media-picker-modal') as UmbMediaPickerModalElement;
	};

	const waitForMessage = async (element: UmbMediaPickerModalElement, key: string) => {
		const message = element.localize.term(key);
		await waitUntil(
			() => element.shadowRoot?.textContent?.includes(message),
			`Expected the message "${message}" to be rendered`,
			// The search is debounced.
			{ timeout: 3000 },
		);
	};

	const search = (element: UmbMediaPickerModalElement, query: string) => {
		const input = element.shadowRoot?.querySelector<UUIInputElement>('uui-input[name="media-search"]');
		input!.value = query;
		input!.dispatchEvent(new Event('input'));
	};

	describe('browsing', () => {
		it('says the user has no access when the media are forbidden', async () => {
			useMockHandlers(http.get(umbracoPath('/tree/media/root'), failWith(403)));
			const element = await render();

			await waitForMessage(element, 'picker_loadForbiddenMessage');
		});

		it('says the media could not be loaded when the request fails for another reason', async () => {
			useMockHandlers(http.get(umbracoPath('/tree/media/root'), failWith(500)));
			const element = await render();

			await waitForMessage(element, 'picker_loadErrorMessage');
		});
	});

	describe('searching', () => {
		it('says the user has no access when the search is forbidden', async () => {
			useMockHandlers(http.get(umbracoPath('/item/media/search'), failWith(403)));
			const element = await render();

			search(element, 'image');

			await waitForMessage(element, 'picker_loadForbiddenMessage');
		});

		it('says the search could not be completed when it fails for another reason', async () => {
			useMockHandlers(http.get(umbracoPath('/item/media/search'), failWith(500)));
			const element = await render();

			search(element, 'image');

			await waitForMessage(element, 'picker_loadErrorMessage');
		});
	});
});
