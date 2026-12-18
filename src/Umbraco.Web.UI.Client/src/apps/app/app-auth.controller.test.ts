import { UmbAppAuthController } from './app-auth.controller.js';
import { expect } from 'vitest';
import { aTimeout, waitUntil } from '@open-wc/testing-helpers';
import { UMB_AUTH_CONTEXT } from '@umbraco-cms/backoffice/auth';
import type { UmbUserLoginState } from '@umbraco-cms/backoffice/auth';
import { UmbContextProvider } from '@umbraco-cms/backoffice/context-api';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { BehaviorSubject, Subject } from '@umbraco-cms/backoffice/external/rxjs';
import { UMB_CURRENT_USER_CONTEXT } from '@umbraco-cms/backoffice/current-user';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UMB_STORAGE_REDIRECT_URL } from '@umbraco-cms/backoffice/utils';

@customElement('test-app-auth-controller-host')
class UmbTestAppAuthControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbAppAuthController', () => {
	let hostElement: UmbTestAppAuthControllerHostElement;
	let provider: UmbContextProvider;
	let currentUserProvider: UmbContextProvider;
	let controller: UmbAppAuthController;
	let timeoutSignal: Subject<void>;
	let userChanged: Subject<void>;
	let loadedUser: BehaviorSubject<string | undefined>;
	let boundUsers: Array<string>;
	let flows: Array<{ userLoginState: UmbUserLoginState; finish: (isAuthorized: boolean) => void }>;

	beforeEach(async () => {
		timeoutSignal = new Subject<void>();
		userChanged = new Subject<void>();
		boundUsers = [];
		provider = new UmbContextProvider(document.body, UMB_AUTH_CONTEXT, {
			getHostElement: () => document.body,
			timeoutSignal: timeoutSignal.asObservable(),
			userChanged: userChanged.asObservable(),
			bindUser: (unique: string) => boundUsers.push(unique),
		} as never);
		provider.hostConnected();
		loadedUser = new BehaviorSubject<string | undefined>(undefined);
		currentUserProvider = new UmbContextProvider(document.body, UMB_CURRENT_USER_CONTEXT, {
			getHostElement: () => document.body,
			unique: loadedUser.asObservable(),
		} as never);
		currentUserProvider.hostConnected();

		hostElement = new UmbTestAppAuthControllerHostElement();
		document.body.appendChild(hostElement);
		controller = new UmbAppAuthController(hostElement);

		// Each sign-in flow stays open until the test finishes it, as the sign-in overlay does
		flows = [];
		controller.makeAuthorizationRequest = (userLoginState: UmbUserLoginState = 'loggingIn') =>
			new Promise<boolean>((resolve) => flows.push({ userLoginState, finish: resolve }));

		await waitUntil(() => timeoutSignal.observed);
	});

	afterEach(() => {
		controller.destroy();
		hostElement.remove();
		provider.destroy();
		currentUserProvider.destroy();
	});

	it('starts one timed-out sign-in flow per session end', async () => {
		timeoutSignal.next();
		timeoutSignal.next();

		expect(flows).to.have.lengthOf(1);
		expect(flows[0].userLoginState).to.equal('timedOut');

		// Once the user has signed in again, the next session end starts a new flow
		flows[0].finish(true);
		await aTimeout(0);
		timeoutSignal.next();

		expect(flows).to.have.lengthOf(2);
	});

	it('binds the page to the user it loads', async () => {
		loadedUser.next('admin');

		await waitUntil(() => boundUsers.length > 0);
		expect(boundUsers).to.deep.equal(['admin']);
	});

	it('starts the backoffice over when the session has passed to another user', async () => {
		let restarts = 0;
		controller.restartForNewUser = () => {
			restarts++;
		};
		await waitUntil(() => userChanged.observed);

		userChanged.next();

		expect(restarts).to.equal(1);
	});

	it('lets no unsaved-changes guard hold the page when it starts over for another user', () => {
		// A guard registered once the app has started, as an editor with unsaved changes does
		const guard = (event: Event) => event.preventDefault();
		window.addEventListener('beforeunload', guard);
		// Cancels the navigation before it unloads the page, so the test page stays open
		const { navigation } = window as unknown as { navigation: EventTarget };
		const stay = (event: Event) => event.preventDefault();
		navigation.addEventListener('navigate', stay);
		try {
			controller.restartForNewUser();

			const unload = new Event('beforeunload', { cancelable: true });
			window.dispatchEvent(unload);
			expect(unload.defaultPrevented).to.be.false;
		} finally {
			window.removeEventListener('beforeunload', guard);
			navigation.removeEventListener('navigate', stay);
		}
	});
});

describe('UmbAppAuthController return URL', () => {
	const pageUrl = window.location.href;
	let hostElement: UmbTestAppAuthControllerHostElement;
	let provider: UmbContextProvider;
	let controller: UmbAppAuthController;
	let isAuthorized: boolean;
	let requestedProviders: Array<string>;
	let timeoutSignal: Subject<void>;

	beforeEach(async () => {
		sessionStorage.clear();
		timeoutSignal = new Subject<void>();
		isAuthorized = false;
		requestedProviders = [];
		provider = new UmbContextProvider(document.body, UMB_AUTH_CONTEXT, {
			getHostElement: () => document.body,
			timeoutSignal: timeoutSignal.asObservable(),
			userChanged: new Subject<void>().asObservable(),
			bindUser: () => {},
			getIsAuthorized: () => isAuthorized,
			makeAuthorizationRequest: async (providerName: string) => {
				requestedProviders.push(providerName);
			},
		} as never);
		provider.hostConnected();
		umbExtensionsRegistry.register({
			type: 'authProvider',
			alias: 'Test.AuthProvider.External',
			name: 'Test External Auth Provider',
			forProviderName: 'Umbraco.Test',
			meta: { behavior: { autoRedirect: true } },
		});

		hostElement = new UmbTestAppAuthControllerHostElement();
		document.body.appendChild(hostElement);
		controller = new UmbAppAuthController(hostElement);
		await waitUntil(() => timeoutSignal.observed);
	});

	afterEach(() => {
		// Losing the auth context on teardown signals a timeout, which must not start a real sign-in flow
		controller.makeAuthorizationRequest = async () => false;
		controller.destroy();
		hostElement.remove();
		provider.destroy();
		umbExtensionsRegistry.unregister('Test.AuthProvider.External');
		history.replaceState(null, '', pageUrl);
		sessionStorage.clear();
	});

	/**
	 * Runs the action while catching any navigation it starts, which is cancelled so the test page stays open.
	 * @param {() => unknown} action The action that may navigate.
	 * @returns {Promise<Array<{ url: string; type: string }>>} The navigations the action started.
	 */
	async function catchNavigations(action: () => unknown) {
		const navigations: Array<{ url: string; type: string }> = [];
		const { navigation } = window as unknown as { navigation: EventTarget };
		const stay = (event: Event) => {
			const navigateEvent = event as Event & { destination: { url: string }; navigationType: string };
			navigations.push({ url: navigateEvent.destination.url, type: navigateEvent.navigationType });
			event.preventDefault();
		};
		navigation.addEventListener('navigate', stay);
		try {
			await action();
		} finally {
			navigation.removeEventListener('navigate', stay);
		}
		return navigations;
	}

	for (const parameter of ['ReturnUrl', 'returnPath']) {
		it(`returns a signed-out user to the ${parameter} in the query after signing in`, async () => {
			history.replaceState(null, '', `/umbraco?${parameter}=${encodeURIComponent('/umbraco/section/media')}`);

			await controller.makeAuthorizationRequest();

			expect(requestedProviders).to.deep.equal(['Umbraco.Test']);
			expect(sessionStorage.getItem(UMB_STORAGE_REDIRECT_URL)).to.equal(
				new URL('/umbraco/section/media', window.location.origin).href,
			);
		});

		it(`sends a signed-in user straight on to the ${parameter} in the query`, async () => {
			isAuthorized = true;
			history.replaceState(
				null,
				'',
				`/umbraco?${parameter}=${encodeURIComponent('/umbraco/management/api/v1/server/status')}`,
			);

			let redirected: boolean | undefined;
			const navigations = await catchNavigations(async () => {
				redirected = await controller.redirectToReturnUrl();
			});

			expect(redirected).to.be.true;
			expect(navigations).to.deep.equal([
				{ url: new URL('/umbraco/management/api/v1/server/status', window.location.origin).href, type: 'replace' },
			]);
		});
	}

	it('prefers the ReturnUrl over the returnPath', async () => {
		history.replaceState(
			null,
			'',
			'/umbraco?returnPath=%2Fumbraco%2Fsection%2Fsettings&ReturnUrl=%2Fumbraco%2Fsection%2Fmedia',
		);

		await controller.makeAuthorizationRequest();

		expect(sessionStorage.getItem(UMB_STORAGE_REDIRECT_URL)).to.equal(
			new URL('/umbraco/section/media', window.location.origin).href,
		);
	});

	for (const returnUrl of [
		'https://example.com/umbraco',
		'//example.com/umbraco',
		'/\\example.com',
		'javascript:alert(1)',
		'http://',
		'https://[',
	]) {
		it(`returns to the current page instead of a return URL that is off this site or invalid (${returnUrl})`, async () => {
			history.replaceState(null, '', `/umbraco/section/content?ReturnUrl=${encodeURIComponent(returnUrl)}`);

			await controller.makeAuthorizationRequest();

			expect(sessionStorage.getItem(UMB_STORAGE_REDIRECT_URL)).to.equal(window.location.href);
		});

		it(`keeps a signed-in user on the page instead of a return URL that is off this site or invalid (${returnUrl})`, async () => {
			isAuthorized = true;
			history.replaceState(null, '', `/umbraco?ReturnUrl=${encodeURIComponent(returnUrl)}`);

			let redirected: boolean | undefined;
			const navigations = await catchNavigations(async () => {
				redirected = await controller.redirectToReturnUrl();
			});

			expect(redirected).to.be.false;
			expect(navigations).to.be.empty;
		});
	}

	it('keeps a signed-in user on the page when the query has no return URL', async () => {
		isAuthorized = true;
		history.replaceState(null, '', '/umbraco/section/content');

		let redirected: boolean | undefined;
		const navigations = await catchNavigations(async () => {
			redirected = await controller.redirectToReturnUrl();
		});

		expect(redirected).to.be.false;
		expect(navigations).to.be.empty;
	});

	it('leaves a signed-out user on the page, to sign in first', async () => {
		history.replaceState(null, '', '/umbraco?ReturnUrl=%2Fumbraco%2Fsection%2Fmedia');

		let redirected: boolean | undefined;
		const navigations = await catchNavigations(async () => {
			redirected = await controller.redirectToReturnUrl();
		});

		expect(redirected).to.be.false;
		expect(navigations).to.be.empty;
	});
});
