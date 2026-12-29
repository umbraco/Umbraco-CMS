import { UmbAppAuthCallbackElement } from './app-auth-callback.element.js';
import { expect, vi } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { UmbContextProvider } from '@umbraco-cms/backoffice/context-api';
import { UmbBasicState } from '@umbraco-cms/backoffice/observable-api';
import { UMB_AUTH_CONTEXT } from '@umbraco-cms/backoffice/auth';
import type { UmbAuthContext } from '@umbraco-cms/backoffice/auth';

describe('UmbAppAuthCallbackElement', () => {
	const originalClose = window.close;
	let closeCalls: number;
	let isAuthorized: UmbBasicState<boolean>;
	let claimedAsSignInPopup: boolean;
	let provider: UmbContextProvider;

	beforeEach(() => {
		closeCalls = 0;
		window.close = () => closeCalls++;
		isAuthorized = new UmbBasicState<boolean>(true);
		claimedAsSignInPopup = false;
		const authContext = {
			getHostElement: () => document.body,
			isAuthorized: isAuthorized.asObservable(),
			isSignInPopup: () => Promise.resolve(claimedAsSignInPopup),
		} as unknown as UmbAuthContext;
		provider = new UmbContextProvider(document.body, UMB_AUTH_CONTEXT, authContext);
		provider.hostConnected();
	});

	afterEach(() => {
		provider.hostDisconnected();
		window.close = originalClose;
	});

	it('is defined with its own tag', () => {
		expect(document.createElement('umb-app-auth-callback')).to.be.instanceOf(UmbAppAuthCallbackElement);
	});

	// A sign-in lands here in any tab, also one that another page opened, which a script is allowed to
	// close. Only the window that opened a sign-in popup knows the popup is one.
	it('does not close the window it signed in', async () => {
		const element = await fixture<UmbAppAuthCallbackElement>(html`<umb-app-auth-callback></umb-app-auth-callback>`);
		await element.updateComplete;

		expect(closeCalls).to.equal(0);

		// Removing the element cancels its pending navigation, which would otherwise leave the test page.
		element.remove();
	});

	// The opener cannot close a popup the identity provider cut off from it, so it claims the popup instead.
	it('closes the window once the window that opened it claims it as its sign-in popup', async () => {
		claimedAsSignInPopup = true;
		const element = await fixture<UmbAppAuthCallbackElement>(html`<umb-app-auth-callback></umb-app-auth-callback>`);

		await waitUntil(() => closeCalls === 1, 'the claimed sign-in popup stayed open');

		element.remove();
	});

	// The stubbed close() leaves window.closed false, as a browser that refuses to close the popup does.
	it('still returns to the backoffice when the browser refuses to close the claimed popup', async () => {
		claimedAsSignInPopup = true;
		vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
		try {
			const element = await fixture<UmbAppAuthCallbackElement>(html`<umb-app-auth-callback></umb-app-auth-callback>`);
			await element.updateComplete;
			expect(closeCalls).to.equal(1);

			// Removing the element cancels its pending navigation, so the timer count drops by that one.
			const pending = vi.getTimerCount();
			element.remove();
			expect(pending - vi.getTimerCount(), 'no return to the backoffice was pending').to.equal(1);
		} finally {
			vi.useRealTimers();
		}
	});
});
