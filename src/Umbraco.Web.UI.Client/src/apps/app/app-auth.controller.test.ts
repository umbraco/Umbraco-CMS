import { UmbAppAuthController } from './app-auth.controller.js';
import { aTimeout, expect, waitUntil } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UmbContextProvider } from '@umbraco-cms/backoffice/context-api';
import { UMB_AUTH_CONTEXT, UmbAuthContext } from '@umbraco-cms/backoffice/auth';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UMB_MODAL_MANAGER_CONTEXT } from '@umbraco-cms/backoffice/modal';
import { UMB_CURRENT_USER_CONTEXT } from '@umbraco-cms/backoffice/current-user';
import { getRequestedReturnPath } from '../../packages/core/auth/returnable-route.function.js';
import { BehaviorSubject, Subject } from '@umbraco-cms/backoffice/external/rxjs';

@customElement('test-app-auth-controller-host')
class UmbTestAppAuthControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

/**
 * Two providers, so the cold-boot guard cannot take the single-provider shortcut (which navigates
 * away to the provider instead of opening the modal).
 */
const PROVIDER_ALIASES = ['Test.AuthProvider.One', 'Test.AuthProvider.Two'];

describe('UmbAppAuthController', () => {
	let hostElement: UmbTestAppAuthControllerHostElement;
	let context: UmbAuthContext;
	let controller: UmbAppAuthController;
	let replaceStateCalls: number;
	let openedLoginStates: Array<string>;
	const realReplaceState = history.replaceState;

	beforeEach(() => {
		hostElement = new UmbTestAppAuthControllerHostElement();
		document.body.appendChild(hostElement);

		replaceStateCalls = 0;
		openedLoginStates = [];
		history.replaceState = () => {
			replaceStateCalls++;
		};

		umbExtensionsRegistry.registerMany(
			PROVIDER_ALIASES.map((alias) => ({
				type: 'authProvider' as const,
				alias,
				name: alias,
				forProviderName: alias,
			})),
		);

		const mockModalManager = {
			getHostElement: () => hostElement,
			open: (_host: unknown, _token: unknown, args: { data: { userLoginState: string } }) => {
				openedLoginStates.push(args.data.userLoginState);
				return { onSubmit: () => Promise.resolve({ success: true }) };
			},
			close: () => {},
		};
		const provider = new UmbContextProvider(
			hostElement,
			UMB_MODAL_MANAGER_CONTEXT,
			mockModalManager as unknown as typeof UMB_MODAL_MANAGER_CONTEXT.TYPE,
		);
		provider.hostConnected();

		context = new UmbAuthContext(hostElement, 'http://localhost', '/umbraco', false);
		controller = new UmbAppAuthController(hostElement);
	});

	afterEach(() => {
		history.replaceState = realReplaceState;
		umbExtensionsRegistry.unregisterMany(PROVIDER_ALIASES);
		controller.destroy();
		context.destroy();
		document.body.innerHTML = '';
	});

	it('nudges the router when a cold-boot login succeeds', async () => {
		// The guard resolved false, so no route was rendered and the router slot is on its loading
		// fallback. A session arriving from a peer tab produces no history change of its own, so
		// without the nudge the tab sits on the spinner.
		expect(await controller.isAuthorized()).to.be.false;
		await aTimeout(50);

		expect(openedLoginStates).to.eql(['loggedOut']);
		expect(replaceStateCalls).to.equal(1);
	});

	// The timed-out route is already rendered behind the modal and may hold unsaved work, so it must
	// be left strictly alone — re-running the guard risks re-rendering it. Closing the modal is
	// enough, because the view was never taken away.
	it('does not touch the router when a timed-out session is re-authenticated', async () => {
		// Let the controller resolve the auth context and subscribe; timeoutSignal does not replay,
		// so an emission before it subscribes would simply be lost.
		await aTimeout(50);

		context.timeOut();
		// timeoutSignal is auditTime(1000), so the observer fires a beat later.
		await aTimeout(1200);

		expect(openedLoginStates).to.eql(['timedOut']);
		expect(replaceStateCalls).to.equal(0);
	});

	it('binds the page to the user it loads', async () => {
		const boundUsers: Array<string> = [];
		context.bindUser = (unique: string) => {
			boundUsers.push(unique);
		};
		const loadedUser = new BehaviorSubject<string | undefined>(undefined);
		const currentUserProvider = new UmbContextProvider(hostElement, UMB_CURRENT_USER_CONTEXT, {
			getHostElement: () => hostElement,
			unique: loadedUser.asObservable(),
		} as never);
		currentUserProvider.hostConnected();

		loadedUser.next('admin');

		await waitUntil(() => boundUsers.length > 0);
		expect(boundUsers).to.deep.equal(['admin']);
	});

	it('starts the backoffice over when the session has passed to another user', async () => {
		let restarts = 0;
		controller.restartForNewUser = () => {
			restarts++;
		};
		await aTimeout(50);

		context.bindUser('admin');
		context.bindUser('editor');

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
	let backofficePath: string;
	let timeoutSignal: Subject<void>;

	beforeEach(async () => {
		timeoutSignal = new Subject<void>();
		isAuthorized = false;
		backofficePath = '/umbraco';
		provider = new UmbContextProvider(document.body, UMB_AUTH_CONTEXT, {
			getHostElement: () => document.body,
			timeoutSignal: timeoutSignal.asObservable(),
			userChanged: new Subject<void>().asObservable(),
			bindUser: () => {},
			getIsAuthorized: () => isAuthorized,
			getRequestedReturnPath: () => getRequestedReturnPath(new URL(window.location.href), backofficePath),
		} as never);
		provider.hostConnected();

		hostElement = new UmbTestAppAuthControllerHostElement();
		document.body.appendChild(hostElement);
		controller = new UmbAppAuthController(hostElement);
		await waitUntil(() => timeoutSignal.observed);
	});

	afterEach(() => {
		controller.destroy();
		hostElement.remove();
		provider.destroy();
		history.replaceState(null, '', pageUrl);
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
		isAuthorized = true;
		history.replaceState(
			null,
			'',
			'/umbraco?returnPath=%2Fumbraco%2Fsection%2Fsettings&ReturnUrl=%2Fumbraco%2Fsection%2Fmedia',
		);

		const navigations = await catchNavigations(() => controller.redirectToReturnUrl());

		expect(navigations).to.deep.equal([
			{ url: new URL('/umbraco/section/media', window.location.origin).href, type: 'replace' },
		]);
	});

	for (const returnUrl of [
		'https://example.com/umbraco',
		'//example.com/umbraco',
		'/\\example.com',
		'javascript:alert(1)',
		'http://',
		'https://[',
		'/.//example.com/umbraco',
	]) {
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

	for (const route of ['logout', 'auth-callback', 'error', 'install']) {
		it(`keeps a signed-in user on the page instead of a return URL to a route that renders without a session (${route})`, async () => {
			isAuthorized = true;
			history.replaceState(null, '', `/umbraco?ReturnUrl=${encodeURIComponent(`/umbraco/${route}`)}`);

			let redirected: boolean | undefined;
			const navigations = await catchNavigations(async () => {
				redirected = await controller.redirectToReturnUrl();
			});

			expect(redirected).to.be.false;
			expect(navigations).to.be.empty;
		});
	}

	it('knows the routes that render without a session from the configured back office path', async () => {
		isAuthorized = true;
		backofficePath = '/';
		history.replaceState(null, '', '/?ReturnUrl=%2Flogout');

		const navigations = await catchNavigations(() => controller.redirectToReturnUrl());

		expect(navigations).to.be.empty;
	});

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
