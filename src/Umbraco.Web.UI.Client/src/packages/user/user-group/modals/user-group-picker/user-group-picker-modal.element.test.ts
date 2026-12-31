import { useMockHandlers, resetMockHandlers } from '../../../../../../mocks/index.js';
import { UmbUserGroupDetailStore } from '../../repository/detail/user-group-detail.store.js';
import type { UmbUserGroupPickerModalElement } from './user-group-picker-modal.element.js';
import { expect } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import './user-group-picker-modal.element.js';

const { http, HttpResponse } = window.MockServiceWorker;

@customElement('umb-test-user-group-picker-modal-host')
class UmbTestUserGroupPickerModalHostElement extends UmbElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbUserGroupDetailStore(this);
	}
}

describe('UmbUserGroupPickerModalElement failing to load', () => {
	afterEach(() => resetMockHandlers());

	const render = async (status: number) => {
		useMockHandlers(
			http.get(umbracoPath('/filter/user-group'), () =>
				// Shaped like the problem details the backoffice's API interceptor turns every error response into.
				HttpResponse.json({ status, title: 'Error', type: 'Error' }, { status }),
			),
		);
		const host = await fixture<UmbTestUserGroupPickerModalHostElement>(
			html`<umb-test-user-group-picker-modal-host
				><umb-user-group-picker-modal></umb-user-group-picker-modal
			></umb-test-user-group-picker-modal-host>`,
		);
		const element = host.querySelector('umb-user-group-picker-modal') as UmbUserGroupPickerModalElement;
		const messages = [
			element.localize.term('picker_loadForbiddenMessage'),
			element.localize.term('picker_loadErrorMessage'),
		];
		await waitUntil(
			() => messages.some((message) => element.shadowRoot?.textContent?.includes(message)),
			'No load error message was rendered',
		);
		return element;
	};

	it('says the user has no access when the user groups are forbidden', async () => {
		const element = await render(403);

		expect(element.shadowRoot?.textContent).to.include(element.localize.term('picker_loadForbiddenMessage'));
	});

	it('says the user groups could not be loaded when the request fails for another reason', async () => {
		const element = await render(500);

		expect(element.shadowRoot?.textContent).to.include(element.localize.term('picker_loadErrorMessage'));
	});
});
