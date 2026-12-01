import { useMockHandlers, resetMockHandlers } from '../../../../../../mocks/index.js';
import { UmbMemberDetailStore } from '../../repository/detail/member-detail.store.js';
import { UmbMemberItemStore } from '../../item/repository/member-item.store.js';
import type { UmbMemberPickerModalElement } from './member-picker-modal.element.js';
import { expect, fixture, html, waitUntil } from '@open-wc/testing';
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
});

describe('UmbMemberPickerModalElement listing members', () => {
	afterEach(() => resetMockHandlers());

	const member = (id: string) => ({
		id,
		email: `${id}@example.test`,
		username: id,
		kind: 'Default',
		memberType: { id: 'member-type-1', icon: 'icon-users' },
		variants: [{ name: `Member ${id}`, culture: null }],
		values: [],
		flags: [],
		isApproved: true,
		isLockedOut: false,
		isTwoFactorEnabled: false,
		failedPasswordAttempts: 0,
		groups: [],
	});

	it('shows the members the same way as its search results', async () => {
		useMockHandlers(
			http.get(umbracoPath('/filter/member'), () =>
				HttpResponse.json({ items: [member('a'), member('b')], total: 2 }),
			),
		);
		const host = await fixture<UmbTestMemberPickerModalHostElement>(
			html`<umb-test-member-picker-modal-host
				><umb-member-picker-modal></umb-member-picker-modal
			></umb-test-member-picker-modal-host>`,
		);
		const element = host.querySelector('umb-member-picker-modal') as UmbMemberPickerModalElement;
		const rows = () => [...(element.shadowRoot?.querySelectorAll('umb-member-picker-search-result-item') ?? [])];
		await waitUntil(() => rows().length === 2, 'The members were not rendered as search result items');

		expect(rows().map((row) => (row as HTMLElement & { item?: { name?: string } }).item?.name)).to.deep.equal([
			'Member a',
			'Member b',
		]);
		expect(element.shadowRoot?.querySelectorAll('uui-menu-item').length).to.equal(0);
	});
});
