import { useMockHandlers, resetMockHandlers } from '../../../../../mocks/index.js';
import { umbUserMockDb } from '../../../../../mocks/db/user.db.js';
import { UmbCurrentUserConfigStore } from '../../current-user/repository/current-user-config.store.js';
import { UmbUserConfigStore } from '../../user/repository/config/user-config.store.js';
import type { UmbChangePasswordModalElement } from './change-password-modal.element.js';
import { expect } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UmbNotificationContext } from '@umbraco-cms/backoffice/notification';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import type { UUIInputPasswordElement } from '@umbraco-cms/backoffice/external/uui';
import './change-password-modal.element.js';

const { http, HttpResponse } = window.MockServiceWorker;

@customElement('umb-test-change-password-modal-host')
class UmbTestChangePasswordModalHostElement extends UmbElementMixin(HTMLElement) {
	readonly currentUserConfigStore: UmbCurrentUserConfigStore;

	constructor() {
		super();
		new UmbUserConfigStore(this);
		this.currentUserConfigStore = new UmbCurrentUserConfigStore(this);
		new UmbNotificationContext(this);
	}
}

describe('UmbChangePasswordModalElement', () => {
	describe('for a user without access to the Users section', () => {
		const { passwordConfiguration } = umbUserMockDb.getCurrentConfiguration();
		let element: UmbChangePasswordModalElement;
		let newPasswordInput: UUIInputPasswordElement;

		const validationMessageFor = (password: string) => {
			newPasswordInput.value = password;
			newPasswordInput.checkValidity();
			return newPasswordInput.validationMessage;
		};

		beforeEach(async () => {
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
			element = host.querySelector('umb-change-password-modal') as UmbChangePasswordModalElement;
			newPasswordInput = element.shadowRoot!.querySelector<UUIInputPasswordElement>('#newPassword')!;

			await waitUntil(
				() => host.currentUserConfigStore.getState() !== null,
				'Expected the current user configuration to load',
			);
			await element.updateComplete;
		});

		afterEach(() => resetMockHandlers());

		it('rejects a password shorter than the configured minimum length', () => {
			const tooShort = 'Aa1!'.padEnd(passwordConfiguration.minimumPasswordLength - 1, 'a');

			expect(validationMessageFor(tooShort)).to.equal(
				element.localize.term('user_newPasswordFormatLengthTip', [passwordConfiguration.minimumPasswordLength]),
			);
		});

		it('rejects a password without a digit when a digit is required', () => {
			expect(passwordConfiguration.requireDigit).to.be.true;
			const withoutDigit = 'Aa!'.padEnd(passwordConfiguration.minimumPasswordLength, 'a');

			expect(validationMessageFor(withoutDigit)).to.equal(element.localize.term('user_passwordRequiresDigit'));
		});
	});
});
