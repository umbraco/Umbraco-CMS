import { useMockHandlers, resetMockHandlers } from '../../../../../../mocks/index.js';
import { UmbMemberDetailStore } from '../../repository/detail/member-detail.store.js';
import { UmbMemberItemStore } from '../../item/repository/member-item.store.js';
import type { UmbMemberPickerModalElement } from './member-picker-modal.element.js';
import { expect } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UmbNotificationContext } from '@umbraco-cms/backoffice/notification';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import './member-picker-modal.element.js';

const { http, HttpResponse } = window.MockServiceWorker;

@customElement('umb-test-member-picker-modal-host')
class UmbTestMemberPickerModalHostElement extends UmbElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbMemberDetailStore(this);
		new UmbMemberItemStore(this);
		new UmbNotificationContext(this);
	}
}

describe('UmbMemberPickerModalElement failing to load', () => {
	afterEach(() => resetMockHandlers());

	const render = async (status: number) => {
		useMockHandlers(
			http.get(umbracoPath('/filter/member'), () =>
				// Shaped like the problem details the backoffice's API interceptor turns every error response into.
				HttpResponse.json({ status, title: 'Error', type: 'Error' }, { status }),
			),
		);
		const host = await fixture<UmbTestMemberPickerModalHostElement>(
			html`<umb-test-member-picker-modal-host
				><umb-member-picker-modal></umb-member-picker-modal
			></umb-test-member-picker-modal-host>`,
		);
		const element = host.querySelector('umb-member-picker-modal') as UmbMemberPickerModalElement;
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

	it('says the user has no access when the members are forbidden', async () => {
		const element = await render(403);

		expect(element.shadowRoot?.textContent).to.include(element.localize.term('picker_loadForbiddenMessage'));
	});

	it('says the members could not be loaded when the request fails for another reason', async () => {
		const element = await render(500);

		expect(element.shadowRoot?.textContent).to.include(element.localize.term('picker_loadErrorMessage'));
	});

	it('does not offer a search, as the search queries the same members', async () => {
		const element = await render(403);

		expect(element.shadowRoot?.querySelector('umb-picker-search-field') !== null).to.be.false;
		expect(element.shadowRoot?.querySelector('umb-picker-search-result') !== null).to.be.false;
	});
});
