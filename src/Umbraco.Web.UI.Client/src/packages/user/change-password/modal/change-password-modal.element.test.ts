import { useMockHandlers, resetMockHandlers } from '../../../../../mocks/index.js';
import { UmbCurrentUserConfigStore } from '../../current-user/repository/current-user-config.store.js';
import { UmbUserConfigStore } from '../../user/repository/config/user-config.store.js';
import type { UmbChangePasswordModalElement } from './change-password-modal.element.js';
import { expect, fixture, html, waitUntil } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UmbNotificationContext } from '@umbraco-cms/backoffice/notification';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import type { UUIInputPasswordElement } from '@umbraco-cms/backoffice/external/uui';
import './change-password-modal.element.js';

const { http, HttpResponse } = window.MockServiceWorker;

@customElement('umb-test-change-password-modal-host')
class UmbTestChangePasswordModalHostElement extends UmbElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbUserConfigStore(this);
		new UmbCurrentUserConfigStore(this);
		new UmbNotificationContext(this);
	}
}

describe('UmbChangePasswordModalElement', () => {
	afterEach(() => resetMockHandlers());

	it('applies the password rules for a user without access to the Users section', async () => {
		useMockHandlers(
			http.get(umbracoPath('/user/configuration'), () =>
				HttpResponse.json({ status: 403, title: 'Forbidden', type: 'Error' }, { status: 403 }),
			),
		);

		const host = await fixture<UmbTestChangePasswordModalHostElement>(
			html`<umb-test-change-password-modal-host
				><umb-change-password-modal></umb-change-password-modal
			></umb-test-change-password-modal-host>`,
		);
		const element = host.querySelector('umb-change-password-modal') as UmbChangePasswordModalElement;
		const input = element.shadowRoot!.querySelector<UUIInputPasswordElement>('#newPassword')!;

		const message = element.localize.term('user_newPasswordFormatLengthTip', [8]);
		await waitUntil(() => {
			input.value = '';
			input.value = 'Aa1!';
			input.checkValidity();
			return input.validationMessage === message;
		}, 'Expected a too short password to be rejected with the minimum length message');
	});
});
