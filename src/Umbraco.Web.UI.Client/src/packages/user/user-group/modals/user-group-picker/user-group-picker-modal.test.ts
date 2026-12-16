import { UmbUserGroupDetailStore } from '../../repository/detail/user-group-detail.store.js';
import { UmbUserGroupPickerModalElement } from './user-group-picker-modal.element.js';
import { expect } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';

@customElement('umb-test-user-group-picker-modal-store-host')
class UmbTestUserGroupPickerModalStoreHostElement extends UmbElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbUserGroupDetailStore(this);
	}
}

describe('UmbUserGroupPickerModalElement', () => {
	let element: UmbUserGroupPickerModalElement;

	beforeEach(async () => {
		const host = await fixture<UmbTestUserGroupPickerModalStoreHostElement>(
			html`<umb-test-user-group-picker-modal-store-host
				><umb-user-group-picker-modal></umb-user-group-picker-modal
			></umb-test-user-group-picker-modal-store-host>`,
		);
		element = host.querySelector('umb-user-group-picker-modal')!;
		await waitUntil(() => element.shadowRoot?.querySelector('umb-user-group-ref'), 'No user groups were rendered');
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbUserGroupPickerModalElement);
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await expect(element).shadowDom.to.be.accessible(defaultA11yConfig);
		});
	}
});
