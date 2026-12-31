import { useMockHandlers, resetMockHandlers } from '../../../../../mocks/index.js';
import { UmbUserGroupDetailStore } from '../../user-group/repository/detail/user-group-detail.store.js';
import type { UmbUserCollectionHeaderElement } from './user-collection-header.element.js';
import { expect } from 'vitest';
import { aTimeout, fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import './user-collection-header.element.js';

const { http, HttpResponse } = window.MockServiceWorker;

@customElement('umb-test-user-collection-header-host')
class UmbTestUserCollectionHeaderHostElement extends UmbElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbUserGroupDetailStore(this);
	}
}

const renderHeader = async () => {
	const host = await fixture<UmbTestUserCollectionHeaderHostElement>(
		html`<umb-test-user-collection-header-host
			><umb-user-collection-header></umb-user-collection-header
		></umb-test-user-collection-header-host>`,
	);
	return host.querySelector('umb-user-collection-header') as UmbUserCollectionHeaderElement;
};

// A boolean keeps a failing assertion from serialising the whole button element into its message.
const offersGroupFilter = (element: UmbUserCollectionHeaderElement) =>
	element.shadowRoot?.querySelector('[popovertarget="popover-user-group-filter"]') !== null;

describe('UmbUserCollectionHeaderElement', () => {
	afterEach(() => resetMockHandlers());

	it('offers the group filter when the user groups load', async () => {
		useMockHandlers(http.get(umbracoPath('/filter/user-group'), () => HttpResponse.json({ items: [], total: 0 })));

		const element = await renderHeader();
		// Let the user group request settle.
		await aTimeout(100);
		await element.updateComplete;
		expect(offersGroupFilter(element)).to.be.true;
	});

	it('hides the group filter when the user groups cannot be loaded', async () => {
		useMockHandlers(
			http.get(umbracoPath('/filter/user-group'), () =>
				// Shaped like the problem details the backoffice's API interceptor turns every error response into.
				HttpResponse.json({ status: 403, title: 'Forbidden', type: 'Error' }, { status: 403 }),
			),
		);

		// The filter shows until the failed request comes back, so wait for that rather than a fixed time.
		const element = await renderHeader();
		await element.updateComplete;
		await waitUntil(() => !offersGroupFilter(element), 'the group filter is still offered');
	});
});
