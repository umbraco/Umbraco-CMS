import { useMockHandlers, resetMockHandlers } from '../../../../../mocks/index.js';
import { UmbUserGroupDetailStore } from '../../user-group/repository/detail/user-group-detail.store.js';
import { UmbUserCollectionContext } from './user-collection.context.js';
import type { UmbUserCollectionHeaderElement } from './user-collection-header.element.js';
import { aTimeout, expect, fixture, html } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import type { UUICheckboxElement } from '@umbraco-cms/backoffice/external/uui';
import './user-collection-header.element.js';

const { http, HttpResponse } = window.MockServiceWorker;

@customElement('umb-test-user-collection-header-host')
class UmbTestUserCollectionHeaderHostElement extends UmbElementMixin(HTMLElement) {
	collectionContext = new UmbUserCollectionContext(this);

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
	const element = host.querySelector('umb-user-collection-header') as UmbUserCollectionHeaderElement;
	// Let the user group request settle.
	await aTimeout(100);
	await element.updateComplete;
	return { host, element };
};

const getCheckbox = (element: UmbUserCollectionHeaderElement, selector: string) =>
	element.shadowRoot?.querySelector<UUICheckboxElement>(selector);

describe('UmbUserCollectionHeaderElement', () => {
	afterEach(() => resetMockHandlers());

	it('offers the group filter when the user groups load', async () => {
		useMockHandlers(http.get(umbracoPath('/filter/user-group'), () => HttpResponse.json({ items: [], total: 0 })));

		const { element } = await renderHeader();

		// A boolean keeps a failing assertion from serialising the whole button element into its message.
		expect(element.shadowRoot?.querySelector('[popovertarget="popover-user-group-filter"]') !== null).to.be.true;
	});

	it('hides the group filter when the user groups cannot be loaded', async () => {
		useMockHandlers(
			http.get(umbracoPath('/filter/user-group'), () =>
				// Shaped like the problem details the backoffice's API interceptor turns every error response into.
				HttpResponse.json({ status: 403, title: 'Forbidden', type: 'Error' }, { status: 403 }),
			),
		);

		const { element } = await renderHeader();

		expect(element.shadowRoot?.querySelector('[popovertarget="popover-user-group-filter"]') !== null).to.be.false;
	});

	it('reflects the collection filter in the filter selections', async () => {
		useMockHandlers(
			http.get(umbracoPath('/filter/user-group'), () =>
				HttpResponse.json({ items: [{ id: 'group-1', name: 'Editors' }], total: 1 }),
			),
		);

		const { host, element } = await renderHeader();
		host.collectionContext.setFilter({ userStates: ['Active'], userKinds: ['Api'], userGroupIds: ['group-1'] });
		await element.updateComplete;

		expect(getCheckbox(element, 'uui-checkbox[name="state"][value="Active"]')?.checked).to.be.true;
		expect(getCheckbox(element, 'uui-checkbox[name="kind"][value="Api"]')?.checked).to.be.true;
		expect(getCheckbox(element, 'uui-checkbox[value="group-1"]')?.checked).to.be.true;
	});
});
