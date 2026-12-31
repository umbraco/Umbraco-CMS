import { useMockHandlers, resetMockHandlers } from '../../../../../../mocks/index.js';
import type { UmbMemberGroupPickerModalElement } from './member-group-picker-modal.element.js';
import { expect } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import './member-group-picker-modal.element.js';

const { http, HttpResponse } = window.MockServiceWorker;

describe('UmbMemberGroupPickerModalElement failing to load', () => {
	afterEach(() => resetMockHandlers());

	const render = async (status: number) => {
		useMockHandlers(
			http.get(umbracoPath('/member-group'), () =>
				// Shaped like the problem details the backoffice's API interceptor turns every error response into.
				HttpResponse.json({ status, title: 'Error', type: 'Error' }, { status }),
			),
		);
		const element = await fixture<UmbMemberGroupPickerModalElement>(
			html`<umb-member-group-picker-modal></umb-member-group-picker-modal>`,
		);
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

	it('says the user has no access when the member groups are forbidden', async () => {
		const element = await render(403);

		expect(element.shadowRoot?.textContent).to.include(element.localize.term('picker_loadForbiddenMessage'));
	});

	it('says the member groups could not be loaded when the request fails for another reason', async () => {
		const element = await render(500);

		expect(element.shadowRoot?.textContent).to.include(element.localize.term('picker_loadErrorMessage'));
	});
});
