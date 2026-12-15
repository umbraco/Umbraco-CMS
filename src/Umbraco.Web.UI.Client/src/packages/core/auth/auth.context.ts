import { generateRandom, UmbAuthClient } from './umb-auth-client.js';
import type { UmbAuthClientEndpoints, UmbTokenEndpointResponse } from './umb-auth-client.js';
import { UMB_AUTH_CONTEXT } from './auth.context.token.js';
import { UmbAuthSessionTimeoutController } from './controllers/auth-session-timeout.controller.js';
import type { UmbOpenApiConfiguration } from './models/openApiConfiguration.js';
import type { ManifestAuthProvider, MetaAuthProvider } from './auth-provider.extension.js';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbContextBase } from '@umbraco-cms/backoffice/class-api';
import { UmbApiInterceptorController, UMB_AUTH_SIGNALER_CONTEXT } from '@umbraco-cms/backoffice/resources';
import { UmbBooleanState, UmbObjectState } from '@umbraco-cms/backoffice/observable-api';
import {
	ReplaySubject,
	Subject,
	distinctUntilChanged,
	throttleTime,
	auditTime,
} from '@umbraco-cms/backoffice/external/rxjs';
import type { Observable } from '@umbraco-cms/backoffice/external/rxjs';
import type { UmbBackofficeExtensionRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { UmbApiClient, umbHttpClient } from '@umbraco-cms/backoffice/http-client';
import { isTestEnvironment, UmbDeprecation } from '@umbraco-cms/backoffice/utils';
// eslint-disable-next-line @typescript-eslint/no-unused-vars -- referenced only via {@link} in a @deprecated JSDoc tag
import type { UMB_SERVER_CONTEXT } from '@umbraco-cms/backoffice/server';

/**
 * The multiplier for the token expiry time.
 * In Umbraco, access_tokens live for a quarter of the time of the refresh_token.
 * We multiply by this to get the full session lifetime.
 */
const TOKEN_EXPIRY_MULTIPLIER = 4;

// Bound the lifetime of a detached sign-in, since a cancelled popup looks identical.
const POPUP_TIMEOUT_MS = 10 * 60 * 1000;
const POPUP_CHANNEL_KEY = 'umb:pkce:popup';

/** Delays (in ms) before each attempt to look up the user behind a new sign-in. */
const SIGNED_IN_USER_LOOKUP_DELAYS_MS = [0, 500, 1500];

export interface UmbAuthSession {
	/** When the access token expires (issuedAt + expiresIn). Used to decide when to refresh. */
	accessTokenExpiresAt: number;
	/** When the full session expires (issuedAt + expiresIn * MULTIPLIER). Used for timeout UI. */
	expiresAt: number;
}

export class UmbAuthContext extends UmbContextBase {
	#isAuthorized = new UmbBooleanState<boolean>(false);
	// Timeout is different from `isAuthorized` because it can occur repeatedly
	#isTimeout = new Subject<void>();
	#isInitialized = new ReplaySubject<void>(1);
	#isBypassed;
	#serverUrl;
	#backofficePath;

	// Auth client (replaces appauth library)
	#client: UmbAuthClient;

	// Session timing — in-memory only, no localStorage
	#session = new UmbObjectState<UmbAuthSession | undefined>(undefined);
	readonly session$ = this.#session.asObservable();

	// Set when the session has ended: a refresh was definitively rejected by the server
	// (e.g. invalid_grant), the user timed out, or sign-out started. Distinguishes "no session
	// yet" from "session is dead" so concurrent and subsequent API requests neither fire their
	// own doomed /token call nor make the ended session active again. Cleared when a new
	// session is established (login, peer tab, completed re-authentication).
	#sessionDead = false;

	// True only during the synchronous #updateSession() call inside the lock callback.
	// Prevents re-entrant /token calls when session$ observers fire synchronously
	// (e.g. keepUserLoggedIn=true with short expiresIn triggers #onSessionExpiring
	// from inside the lock, capturing sessionBefore = newSession so the guard can't help).
	#inSessionUpdateCallback = false;

	// Cross-tab coordination
	#channel: BroadcastChannel;

	// The user the client state of this page belongs to, see bindUser().
	#boundUser?: string;
	// Set once the session has passed to another user. The page holds the previous user's state, so no
	// session is applied to it from then on.
	#hasUserChanged = false;
	// Applies the newest session that waits for the user behind it to be confirmed.
	#heldSession?: () => void;
	#confirmingUser?: Promise<void>;
	#userChanged = new Subject<void>();

	// Popup management
	#authWindowProxy?: WindowProxy | null;
	#popupCleanup?: () => void;

	/**
	 * @deprecated Observe isAuthorized instead. Scheduled for removal in Umbraco 19.
	 */
	readonly #authorizationSignal = new Subject<void>();

	// Track clients that have been configured to prevent duplicate interceptor binding
	#configuredClients = new WeakSet();

	// Lazily initialised on the first configureClient() call. Owns the singleton
	// UmbAuthSignalerContext provided on the host (`<umb-app>`), so we MUST share
	// one instance across every client we configure — instantiating a new controller
	// per call would re-provide the signaler and stack listeners.
	#interceptorController?: UmbApiInterceptorController;

	// Endpoint URLs
	#linkEndpoint;
	#linkKeyEndpoint;
	#unlinkEndpoint;
	#postLogoutRedirectUri;

	/**
	 * Observable that emits once, without a value, when the auth context is initialized.
	 * For consumers: the boot sequence already awaits app entry points before the router evaluates
	 * its guards, so by the time any extension code runs this has long since completed.
	 * @internal
	 * @deprecated Internal boot signal, never intended for public use. Scheduled for removal in Umbraco 19.
	 * @remarks It will only emit once and then complete itself.
	 * @returns {Observable<void>} An observable that emits once when the auth context is initialized.
	 */
	get isInitialized(): Observable<void> {
		new UmbDeprecation({
			deprecated: 'UmbAuthContext.isInitialized',
			solution:
				'Remove the dependency on this signal. It is an internal boot detail — the app awaits app entry points before routing, so extension code always runs after initialization. Scheduled for removal in Umbraco 19.',
			removeInVersion: '19.0.0',
		}).warn();
		return this.#isInitializedObservable;
	}

	/** Internal, non-warning view of {@link UmbAuthContext#isInitialized} for use inside this class. */
	readonly #isInitializedObservable = this.#isInitialized.asObservable();

	/**
	 * Observable that emits true if the user is authorized, otherwise false.
	 * @remarks It will only emit when the authorization state changes.
	 */
	readonly isAuthorized = this.#isAuthorized.asObservable().pipe(distinctUntilChanged());

	/**
	 * Emits when the session has passed to a different user than the one the page is bound to
	 * (see `bindUser()`), or to a user who could not be determined. The new session is not applied:
	 * the page holds client state that belongs to the previous user, so it has to start over rather than
	 * show that state to the user who is signed in now. From then on no session is applied to the page, so
	 * the host has to start it over, or the page stays unauthorized. The app shell handles this by reloading
	 * the backoffice. A sign-in while the page is still open emits again, so the host can try once more.
	 * A user who cannot be determined (every lookup failed) is treated as a different user on purpose, so the
	 * page also starts over, and discards unsaved work, when it is in fact the same user.
	 * @internal
	 */
	readonly userChanged = this.#userChanged.asObservable();

	/**
	 * Observable that acts as a signal and emits when the user has timed out, i.e. the token has expired.
	 * This can be used to show a timeout message to the user.
	 * @remarks It will emit once per second, so it can be used to trigger UI updates or other actions when the user has timed out.
	 */
	readonly timeoutSignal = this.#isTimeout.asObservable().pipe(
		// Audit the timeout signal to ensure that it waits for 1s before allowing another emission, which prevents rapid firing of the signal.
		// This is useful to prevent the UI from being flooded with timeout events.
		auditTime(1000),
	);

	/**
	 * Observable that acts as a signal for when the authorization state changes.
	 * @deprecated Observe isAuthorized instead. Scheduled for removal in Umbraco 19.
	 * @remarks It will emit once per second, so it can be used to trigger UI updates or other actions when the authorization state changes.
	 * @returns {Observable<void>} An observable that emits when the authorization state changes.
	 */
	get authorizationSignal(): Observable<void> {
		new UmbDeprecation({
			deprecated: 'get authorizationSignal',
			solution:
				'Observe isAuthorized instead. This provides more useful information (authorized or not) and is more efficient to consume. Scheduled for removal in Umbraco 19.',
			removeInVersion: '19.0.0',
		}).warn();
		return this.#authorizationSignal.asObservable().pipe(
			// Throttle the signal to ensure that it emits once, then waits for 1s before allowing another emission.
			throttleTime(1000),
		);
	}

	/**
	 * Whether the server is configured to keep users logged in by auto-refreshing before session expiry.
	 * Provided by the backend via the `keep-user-logged-in` attribute on `<umb-app>`.
	 */
	readonly keepUserLoggedIn: boolean;

	constructor(
		host: UmbControllerHost,
		serverUrl: string,
		backofficePath: string,
		isBypassed: boolean,
		keepUserLoggedIn = false,
	) {
		super(host, UMB_AUTH_CONTEXT);
		this.#isBypassed = isBypassed;
		this.#serverUrl = serverUrl;
		this.#backofficePath = backofficePath;
		this.keepUserLoggedIn = keepUserLoggedIn;

		const redirectUri = this.getRedirectUrl();
		this.#postLogoutRedirectUri = this.getPostLogoutRedirectUrl();

		const endpoints: UmbAuthClientEndpoints = {
			authorizationEndpoint: `${serverUrl}/umbraco/management/api/v1/security/back-office/authorize`,
			tokenEndpoint: `${serverUrl}/umbraco/management/api/v1/security/back-office/token`,
			revocationEndpoint: `${serverUrl}/umbraco/management/api/v1/security/back-office/revoke`,
			linkEndpoint: `${serverUrl}/umbraco/management/api/v1/security/back-office/link-login`,
			linkKeyEndpoint: `${serverUrl}/umbraco/management/api/v1/security/back-office/link-login-key`,
			unlinkEndpoint: `${serverUrl}/umbraco/management/api/v1/security/back-office/unlink-login`,
		};

		this.#linkEndpoint = endpoints.linkEndpoint;
		this.#linkKeyEndpoint = endpoints.linkKeyEndpoint;
		this.#unlinkEndpoint = endpoints.unlinkEndpoint;

		this.#client = new UmbAuthClient(endpoints, redirectUri);

		// Set up cross-tab coordination via BroadcastChannel
		this.#channel = new BroadcastChannel('umb:auth');
		this.#channel.onmessage = (evt: MessageEvent) => this.#handleChannelMessage(evt);

		if (!isTestEnvironment()) {
			// Start the session timeout controller
			new UmbAuthSessionTimeoutController(this);
		}

		// The context is usable as soon as it is constructed. This used to be driven from the core
		// entry point via setInitialized(), but the gate is redundant: app.element.ts awaits app entry
		// points before the router evaluates its guards, so provider discovery has already settled by
		// the time anything consumes this.
		this.#setInitialized();

		// When an HTTP interceptor is active it registers an UmbAuthSignalerContext on the host.
		// Consume it to keep authorization state in sync and to react to timeout requests.
		this.consumeContext(UMB_AUTH_SIGNALER_CONTEXT, (signaler) => {
			// Keep the signaler's authorization state in sync with ours
			this.observe(this.isAuthorized, (isAuthorized) => signaler?.setAuthorized(isAuthorized ?? false));
			// React to timeout requests from the interceptor
			this.observe(signaler?.timeoutRequest, () => this.timeOut());
		});
	}

	override destroy(): void {
		// Tear down any in-flight popup auth flow so its window-level message listener
		// and the closed-poll interval don't leak past this context's lifetime.
		this.#popupCleanup?.();
		super.destroy();
		this.#channel.close();
	}

	/**
	 * Initiates the login flow.
	 * @param {string} identityProvider The provider to use for login. Default is 'Umbraco'.
	 * @param {boolean} redirect If true, the user will be redirected to the login page.
	 * @param {string} usernameHint The username hint to use for login.
	 * @param {ManifestAuthProvider} manifest The manifest for the registered provider.
	 * @returns {Promise<void>} Resolves after starting a redirect or when the popup wait ends.
	 */
	async makeAuthorizationRequest(
		identityProvider = 'Umbraco',
		redirect?: boolean,
		usernameHint?: string,
		manifest?: ManifestAuthProvider,
	): Promise<void> {
		this.#popupCleanup?.();
		const redirectUrl = await this.#client.buildAuthorizationUrl(identityProvider, usernameHint);

		if (redirect) {
			// For redirect flows, persist PKCE state in sessionStorage (survives same-tab navigation)
			sessionStorage.setItem(
				'umb:pkce',
				JSON.stringify({
					codeVerifier: this.#client.codeVerifier,
					state: this.#client.state,
				}),
			);
			location.href = redirectUrl;
			return;
		}

		const channelName = POPUP_CHANNEL_KEY + ':' + generateRandom(32);
		const popup = this.#openAuthPopup(redirectUrl, channelName, manifest?.meta?.behavior);
		this.#authWindowProxy = popup;
		if (!popup) {
			this.#client.clearPkceState();
			return;
		}

		const stopListening = this.#listenForVerifierRequests(popup, channelName);
		return this.#waitForPopup(popup, stopListening);
	}

	#openAuthPopup(
		redirectUrl: string,
		channelName: string,
		behavior: MetaAuthProvider['behavior'] = {},
	): WindowProxy | null {
		const target = behavior.popupTarget ?? 'umbracoAuthPopup';
		if (this.#authWindowProxy && !this.#authWindowProxy.closed) {
			const popup = window.open(redirectUrl, target);
			popup?.focus();
			return popup;
		}

		const features =
			behavior.popupFeatures ??
			'width=600,height=600,menubar=no,location=no,resizable=yes,scrollbars=yes,status=no,toolbar=no';

		// A new window inherits a snapshot of sessionStorage. Only the popup needs
		// the random channel name, which is independent of the callback URL.
		sessionStorage.setItem(POPUP_CHANNEL_KEY, channelName);
		try {
			return window.open(redirectUrl, target, features);
		} finally {
			sessionStorage.removeItem(POPUP_CHANNEL_KEY);
		}
	}

	#listenForVerifierRequests(popup: WindowProxy, channelName: string) {
		const codeVerifier = this.#client.codeVerifier;
		const state = this.#client.state;
		const popupChannel = new BroadcastChannel(channelName);
		popupChannel.onmessage = (evt) => {
			if (evt.data?.type === 'pkceRequest' && evt.data.state === state) {
				popupChannel.postMessage({ type: 'pkceResponse', codeVerifier, state });
				popupChannel.close();
			}
		};

		// Listen for PKCE requests from the popup
		const pkceHandler = (evt: MessageEvent) => {
			if (evt.origin !== window.location.origin) return;
			if (evt.data?.type === 'pkceRequest' && evt.data.state === state) {
				// Respond with the code_verifier
				popup.postMessage({ type: 'pkceResponse', codeVerifier, state }, window.location.origin);
			}
		};
		window.addEventListener('message', pkceHandler);

		return () => {
			popupChannel.close();
			window.removeEventListener('message', pkceHandler);
		};
	}

	#waitForPopup(popup: WindowProxy, stopListening: () => void): Promise<void> {
		// A closed proxy can mean cancellation or opener isolation. Resolve the UI
		// wait in either case, but keep the state-bound responder for a late callback.
		return new Promise<void>((resolve) => {
			let expiry: ReturnType<typeof setTimeout> | undefined;
			const cleanup = () => {
				clearInterval(closedPoll);
				clearTimeout(expiry);
				stopListening();
				this.#client.clearPkceState();
				this.#channel.removeEventListener('message', handler);
				this.#popupCleanup = undefined;
				resolve();
			};
			this.#popupCleanup = cleanup;

			const handler = (evt: MessageEvent) => {
				if (evt.data?.type === 'authorized') {
					if (!popup.closed) popup.close();
					cleanup();
				}
			};
			this.#channel.addEventListener('message', handler);

			// Poll for popup closed (user cancelled or closed the window)
			const closedPoll = setInterval(() => {
				if (popup.closed) {
					clearInterval(closedPoll);
					expiry = setTimeout(cleanup, POPUP_TIMEOUT_MS);
					resolve();
				}
			}, 500);
		});
	}

	/**
	 * Completes the login flow.
	 * This is called on the oauth_complete page to exchange the authorization code for tokens.
	 * @returns {Promise<UmbTokenEndpointResponse | null>} The token response timing, or null if no authorization was pending.
	 */
	async completeAuthorizationRequest(): Promise<UmbTokenEndpointResponse | null> {
		const searchParams = new URLSearchParams(window.location.search);
		const code = searchParams.get('code');
		const state = searchParams.get('state');

		if (!code) {
			return null;
		}

		const { codeVerifier, detachedPopup } = await this.#resolveVerifier(state);
		if (!codeVerifier) {
			console.error('[UmbAuthContext] No code_verifier available for authorization code exchange');
			return null;
		}

		const response = await this.#client.exchangeCode(code, codeVerifier);
		if (!response) {
			return null;
		}

		// Set session locally — use #setSessionLocally (not #updateSession) to avoid
		// broadcasting sessionUpdate AND authorized, which would cause a message storm.
		this.#setSessionLocally(response.expiresIn, response.issuedAt);
		this.#isAuthorized.setValue(true);

		// Broadcast to all tabs that authorization is complete
		this.#channel.postMessage({
			type: 'authorized',
			expiresIn: response.expiresIn,
			issuedAt: response.issuedAt,
		});

		// Fire the deprecated signal for external consumers
		this.#authorizationSignal.next();

		// Only a popup that proved possession of its one-time channel can close itself.
		if (detachedPopup) window.close();
		return response;
	}

	/**
	 * Checks if the user is authorized. If Authorization is bypassed, the user is always authorized.
	 * @returns {boolean} True if the user is authorized, otherwise false.
	 */
	getIsAuthorized() {
		if (this.#isBypassed) {
			this.#isAuthorized.setValue(true);
			return true;
		} else {
			const isAuthorized = !!this.#session.getValue();
			this.#isAuthorized.setValue(isAuthorized);
			return isAuthorized;
		}
	}

	/**
	 * Sets the initial state of the auth flow.
	 * First asks existing tabs for their session via BroadcastChannel.
	 * If no peer responds, falls back to a server refresh.
	 * @returns {Promise<void>}
	 */
	async setInitialState(): Promise<void> {
		// If we already have a session, no need to re-initialize
		if (this.#session.getValue()) {
			return;
		}

		// Ask existing tabs for their session state (avoids a /token call for new tabs)
		const peerSession = await this.#requestSessionFromPeers();
		if (peerSession) {
			this.#sessionDead = false;
			this.#session.setValue(peerSession);
			this.#isAuthorized.setValue(true);
			return;
		}

		// No peer responded — try a server refresh.
		// Uses the Web Lock so concurrent calls (from API requests via getLatestToken)
		// are deduplicated — only one actual /token call is made.
		await this.makeRefreshTokenRequest();
	}

	/**
	 * Gets the latest token from the Management API.
	 * With cookie auth, this returns '[redacted]' — the real token is in the httpOnly cookie.
	 * If the session has expired, it will attempt a refresh first.
	 * @example <caption>Using the latest token</caption>
	 * ```js
	 *   const token = await authContext.getLatestToken();
	 *   const result = await fetch('https://my-api.com', { headers: { Authorization: `Bearer ${token}` } });
	 * ```
	 * @see {@link configureClient} for automatic token handling with `@hey-api/openapi-ts` clients.
	 * @see {@link getOpenApiConfiguration} for manual fetch calls with cookie-based auth.
	 * @memberof UmbAuthContext
	 * @returns {Promise<string>} The latest token from the Management API
	 */
	async getLatestToken(): Promise<string> {
		await this.#ensureTokenReady();
		return '[redacted]';
	}

	/**
	 * Forces a token refresh against the server (calls `/token`).
	 * Use this when you need to unconditionally refresh — e.g. session timeout keep-alive.
	 * For per-request token handling, prefer {@link configureClient} which skips the network
	 * call when the access token is still valid.
	 * Uses Web Locks to deduplicate concurrent refresh requests across tabs.
	 * @memberof UmbAuthContext
	 * @returns {Promise<boolean>} True if a usable access token is in hand, otherwise false.
	 * A refresh whose session was superseded while it was in flight reports on the newer
	 * session rather than on the request's own outcome.
	 */
	async validateToken(): Promise<boolean> {
		return this.#isBypassed || this.makeRefreshTokenRequest();
	}

	/**
	 * Attempts to refresh the token using Web Locks to prevent concurrent refresh requests.
	 * @returns {Promise<boolean>} True if a usable access token is in hand, otherwise false.
	 * A refresh whose session was superseded while it was in flight reports on the newer
	 * session rather than on the request's own outcome.
	 */
	async makeRefreshTokenRequest(): Promise<boolean> {
		// A previous refresh was definitively rejected — retrying cannot succeed
		// until a new session is established.
		if (this.#sessionDead) return false;

		// Fallback for environments without Web Locks (some enterprise/kiosk browsers)
		if (!navigator.locks) {
			console.warn('[UmbAuth] navigator.locks is not available — token refresh coordination disabled.');
			if (this.#isAccessTokenValid()) return true;
			return this.#performRefresh();
		}

		// Capture the session before entering the lock queue. Inside the lock we check
		// if the session object was replaced — that means another tab broadcast a
		// sessionUpdate while we were waiting, so we can skip our own /token call.
		// We compare object references (not expiresAt) because keepUserLoggedIn triggers
		// a proactive refresh *before* the access token expires; an expiresAt-based check
		// would incorrectly skip the refresh when the session is still technically valid.
		const sessionBefore = this.#session.getValue();

		// Guard against re-entrant calls: if session$ fired synchronously from inside
		// a lock callback (via #updateSession → observer → keepUserLoggedIn proactive refresh),
		// sessionBefore would equal the already-updated session so the reference check below
		// can't help. Return true immediately — the lock holder already refreshed.
		if (this.#inSessionUpdateCallback) return true;

		return navigator.locks.request('umb:token-refresh', async () => {
			// A queued caller may have latched the session as dead while we waited for the lock
			if (this.#sessionDead) return false;
			if (this.#session.getValue() !== sessionBefore && this.#isAccessTokenValid()) return true;

			return this.#performRefresh();
		});
	}

	/**
	 * Performs the actual refresh request and applies the result.
	 * A definitive rejection (e.g. `invalid_grant`) marks the session as dead, so every
	 * subsequent API request does not fire its own doomed refresh attempt, and times the
	 * user out so the re-authentication flow starts. An outcome that belongs to a session
	 * which has since been superseded is discarded and reported against the newer session
	 * instead, so neither this method nor its callers disturb that session. Transient
	 * failures (network errors, 5xx) leave the session state untouched so a later attempt
	 * can retry.
	 * @returns {Promise<boolean>} True if a usable access token is in hand, otherwise false.
	 */
	async #performRefresh(): Promise<boolean> {
		// Capture the session being refreshed so the outcome can be attributed to it.
		const sessionBefore = this.#session.getValue();
		const result = await this.#client.refreshToken();

		// A newer session replaced the one being refreshed — a sign-in completed via the
		// sessionUpdate broadcast while the request was in flight. Whatever came back
		// describes the superseded session, so it says nothing about the session now in
		// hand: applying a success would overwrite the newer timings (and re-broadcast
		// them), and applying a failure would tear down a session that is perfectly valid.
		// Report on the session actually held instead. Mirrors the identity check in
		// makeRefreshTokenRequest().
		if (this.#session.getValue() !== sessionBefore) {
			return this.#isAccessTokenValid();
		}

		if (result.response) {
			this.#updateSession(result.response.expiresIn, result.response.issuedAt);
			return true;
		}

		// A rejection with no session in hand means nobody is signed in — not that a session
		// expired. Timing out there re-authenticates in a popup and leaves the caller to
		// navigate, where a cold boot needs the ordinary login redirect.
		if (result.fatal) {
			this.#sessionDead = true;
			if (sessionBefore) {
				this.timeOut();
			}
		}
		return false;
	}

	/**
	 * Checks if the current session is still valid.
	 * @deprecated Use {@link getIsAuthorized} or observe {@link session$} instead. Scheduled for removal in Umbraco 19.
	 * @returns {boolean} True if the session has not expired.
	 */
	isSessionValid(): boolean {
		new UmbDeprecation({
			deprecated: 'UmbAuthContext.isSessionValid()',
			solution:
				'Use getIsAuthorized() for a synchronous check, or observe session$ to react to session changes. Scheduled for removal in Umbraco 19.',
			removeInVersion: '19.0.0',
		}).warn();
		return this.#isSessionValid();
	}

	/**
	 * Internal, non-warning implementation of {@link isSessionValid}.
	 * @returns {boolean} True if the session has not expired.
	 */
	#isSessionValid(): boolean {
		const session = this.#session.getValue();
		return !!session && session.expiresAt > Math.floor(Date.now() / 1000);
	}

	/**
	 * Local-only check — no network call.
	 * Returns true if the cached access token has not yet reached its expiry timestamp.
	 * Does NOT check the refresh token or server state.
	 * @returns {boolean} True if the access token has not yet expired.
	 */
	#isAccessTokenValid(): boolean {
		const session = this.#session.getValue();
		return !!session && session.accessTokenExpiresAt > Math.floor(Date.now() / 1000);
	}

	/**
	 * Gate for per-request token handling.
	 * - If the access token is expired: calls {@link validateToken} to refresh it (network call).
	 * - If the access token is still valid but another tab holds the `umb:token-refresh` lock:
	 *   waits for that refresh to finish before returning, so the request is sent with the
	 *   latest cookie and not the token that is about to be revoked (prevents ID2019 errors).
	 * - Otherwise: returns immediately with no network call.
	 */
	async #ensureTokenReady(): Promise<void> {
		// The session is dead and re-authentication is already in progress — let the request
		// proceed (and 401) so the interceptor queues it for replay after re-authentication.
		if (this.#sessionDead) return;
		if (!this.#isAccessTokenValid()) {
			await this.validateToken();
			return;
		}
		if (!navigator.locks) return;
		// Always queue behind the refresh lock with a no-op callback. If the lock is
		// free we acquire it immediately and resolve; if a peer tab holds it we wait
		// behind that holder. This avoids a race window where querying the lock state
		// could return "free" microseconds before another tab acquires it.
		await navigator.locks.request('umb:token-refresh', () => Promise.resolve());
	}

	/**
	 * Binds the page to the user it has loaded client state for. A sign-in that happens after this, in this
	 * tab or another one, is held until the user behind it is known: the same user resumes the page as it
	 * is, so unsaved work survives; any other user is reported through {@link userChanged} instead.
	 * Binding a different user later is reported the same way. The app shell calls this with the user it has loaded.
	 * @internal
	 * @param {string} unique The unique of the user the page has loaded.
	 */
	bindUser(unique: string): void {
		if (!this.#boundUser) {
			this.#boundUser = unique;
			return;
		}
		if (unique !== this.#boundUser) {
			this.#onUserChanged();
		}
	}

	/**
	 * Clears the in-memory session state.
	 * @memberof UmbAuthContext
	 */
	clearTokenStorage() {
		this.#session.setValue(undefined);
		this.#isAuthorized.setValue(false);
		this.#channel.postMessage({ type: 'sessionCleared' });
	}

	/**
	 * Handles the case where the user has timed out, i.e. the token has expired.
	 * This will clear the token storage and set the user as unauthorized.
	 * The session stays ended until the user signs in again: requests made after this
	 * point do not refresh the token.
	 * @memberof UmbAuthContext
	 */
	timeOut() {
		this.#sessionDead = true;
		this.#session.setValue(undefined);
		this.#isAuthorized.setValue(false);
		this.#isTimeout.next();
	}

	/**
	 * Signs the user out by revoking tokens and redirecting to the end session endpoint.
	 * @memberof UmbAuthContext
	 */
	async signOut(): Promise<void> {
		this.#popupCleanup?.();
		// The session ends here: requests made while signing out must not refresh the token
		this.#sessionDead = true;

		// Revoke the token (best-effort)
		await this.#client.revokeToken().catch(() => {});

		// Clear local state (don't call clearTokenStorage — signedOut covers other tabs)
		this.#session.setValue(undefined);
		this.#isAuthorized.setValue(false);
		this.#channel.postMessage({ type: 'signedOut' });

		// Redirect to end session endpoint
		const postLogoutRedirectUri = new URL(this.#postLogoutRedirectUri, window.location.origin);
		const endSessionEndpoint = `${this.#serverUrl}/umbraco/management/api/v1/security/back-office/signout`;
		const postLogoutLocation = new URL(endSessionEndpoint);
		postLogoutLocation.searchParams.set('post_logout_redirect_uri', postLogoutRedirectUri.href);
		location.href = postLogoutLocation.href;
	}

	/**
	 * Get the server url to the Management API.
	 * @memberof UmbAuthContext
	 * @example <caption>Using the server url</caption>
	 * ```js
	 * 	const serverUrl = authContext.getServerUrl();
	 * 	OpenAPI.BASE = serverUrl;
	 * ```
	 * @example <caption></caption>
	 * ```js
	 * 	const config = authContext.getOpenApiConfiguration();
	 * 	const result = await fetch(`${config.base}/umbraco/management/api/v1/my-resource`, {
	 * 		credentials: config.credentials,
	 * 		headers: { Authorization: `Bearer ${await config.token()}` },
	 * 	});
	 * ```
	 * @deprecated Consume {@link UMB_SERVER_CONTEXT} and use its `getServerUrl()` — the canonical source for the server URL. Scheduled for removal in Umbraco 19.
	 * @returns {string} The server url to the Management API
	 */
	getServerUrl() {
		new UmbDeprecation({
			deprecated: 'UmbAuthContext.getServerUrl()',
			solution:
				'Consume UMB_SERVER_CONTEXT from @umbraco-cms/backoffice/server and use its getServerUrl(), which is the canonical source. Scheduled for removal in Umbraco 19.',
			removeInVersion: '19.0.0',
		}).warn();
		return this.#serverUrl;
	}

	/**
	 * Get the default OpenAPI configuration, which is set up to communicate with the Management API.
	 * @remarks This is useful if you want to communicate with your own resources generated by the [@hey-api/openapi-ts](https://github.com/hey-api/openapi-ts) library.
	 * @memberof UmbAuthContext
	 * @example <caption>Using the default OpenAPI configuration</caption>
	 * ```js
	 * const defaultOpenApi = authContext.getOpenApiConfiguration();
	 * client.setConfig({
	 *   base: defaultOpenApi.base,
	 *   auth: defaultOpenApi.token,
	 * });
	 * ```
	 * @returns {UmbOpenApiConfiguration} The default OpenAPI configuration
	 */
	getOpenApiConfiguration(): UmbOpenApiConfiguration {
		return {
			base: this.#serverUrl,
			credentials: 'include',
			token: this.getLatestToken.bind(this),
		};
	}

	/**
	 * Configures a `@hey-api/openapi-ts` generated client for authenticated API calls.
	 *
	 * Sets `baseUrl`, `credentials`, and the `auth` callback (cookie-based with
	 * automatic token refresh via {@link getLatestToken}), and binds the default
	 * response interceptors (401 retry, problem-details error notifications, etc.)
	 * to the client.
	 *
	 * The same auth context owns a single {@link UmbApiInterceptorController} for
	 * the lifetime of the host (`<umb-app>`), so it's safe to call this method for
	 * multiple clients (the core's {@link umbHttpClient} *and* an extension's own
	 * generated client) without registering duplicate auth-signaler contexts.
	 * @example
	 * ```js
	 * const authContext = await this.getContext(UMB_AUTH_CONTEXT);
	 * authContext.configureClient(myClient);
	 * // Now myClient automatically includes auth headers and interceptors
	 * ```
	 * @param {UmbApiClient} client A `@hey-api/openapi-ts` client instance — either {@link umbHttpClient}
	 * or one regenerated by an extension package against its own OpenAPI document.
	 */
	configureClient(client: UmbApiClient): void {
		if (this.#configuredClients.has(client)) return;
		this.#configuredClients.add(client);

		client.setConfig({
			baseUrl: this.#serverUrl,
			credentials: 'include',
			auth: this.getLatestToken.bind(this),
		});

		// Lazy single instance — see #interceptorController field comment. Controller
		// self-registers on the host element via UmbControllerBase, so its lifecycle is
		// managed by the host. `_host` must be a proper UmbControllerHost.
		this.#interceptorController ??= new UmbApiInterceptorController(this._host);
		// Each generated client is structurally identical but TypeScript treats them as
		// distinct generic instantiations. Cast at the boundary; the controller's own
		// signature stays strictly typed against `umbHttpClient`.
		this.#interceptorController.bindDefaultInterceptors(client as unknown as typeof umbHttpClient);
	}

	/**
	 * Sets the auth context as initialized, which means that the auth context is ready to be used.
	 * No code outside Umbraco core should ever call this — doing so opens the provider-discovery gate early.
	 * @internal
	 * @deprecated Internal boot hook, never intended for public use. Scheduled for removal in Umbraco 19.
	 * @remarks The constructor already does this, so calling it again is a no-op on an
	 * already-completed subject. It emits once, without a value.
	 */
	setInitialized() {
		new UmbDeprecation({
			deprecated: 'UmbAuthContext.setInitialized()',
			solution:
				'Do not call this. It is an internal boot hook owned by the core entry point. Scheduled for removal in Umbraco 19.',
			removeInVersion: '19.0.0',
		}).warn();
		this.#setInitialized();
	}

	/** Internal, non-warning implementation of {@link setInitialized}. */
	#setInitialized() {
		this.#isInitialized.next();
		this.#isInitialized.complete();
	}

	/**
	 * Gets all registered auth providers.
	 * @deprecated Query the extension registry directly: `umbExtensionsRegistry.byType('authProvider')`. Scheduled for removal in Umbraco 19.
	 * @remarks The initialization gate this used to add is redundant — the app awaits app entry points
	 * before the router evaluates its guards, so the provider list has already settled by then.
	 * @param {UmbBackofficeExtensionRegistry} extensionsRegistry The extension registry to query.
	 * @returns {Observable<Array<ManifestAuthProvider>>} An observable of the registered auth providers.
	 */
	getAuthProviders(extensionsRegistry: UmbBackofficeExtensionRegistry) {
		new UmbDeprecation({
			deprecated: 'UmbAuthContext.getAuthProviders()',
			solution:
				"Query the extension registry directly with byType('authProvider'). The boot sequence already awaits app entry points before routing, so the provider list has settled. Scheduled for removal in Umbraco 19.",
			removeInVersion: '19.0.0',
		}).warn();
		return this.#getAuthProviders(extensionsRegistry);
	}

	/**
	 * Internal, non-warning implementation of {@link getAuthProviders}.
	 * No initialization gate: the constructor completes #isInitialized, so piping through it only
	 * added a micro-task delay. Ordering is guaranteed by the boot sequence awaiting app entry
	 * points before the router evaluates its guards.
	 * @param {UmbBackofficeExtensionRegistry} extensionsRegistry The extension registry to query.
	 * @returns {Observable<Array<ManifestAuthProvider>>} An observable of the registered auth providers.
	 */
	#getAuthProviders(extensionsRegistry: UmbBackofficeExtensionRegistry) {
		return extensionsRegistry.byType<'authProvider', ManifestAuthProvider>('authProvider');
	}

	/**
	 * Gets the authorized redirect url.
	 * @returns {string} The redirect url, which is the backoffice path.
	 */
	getRedirectUrl() {
		return `${window.location.origin}${this.#backofficePath}${this.#backofficePath.endsWith('/') ? '' : '/'}oauth_complete`;
	}

	/**
	 * Gets the post logout redirect url.
	 * @returns {string} The post logout redirect url, which is the backoffice path with the logout path appended.
	 */
	getPostLogoutRedirectUrl() {
		return `${window.location.origin}${this.#backofficePath}${this.#backofficePath.endsWith('/') ? '' : '/'}logout`;
	}

	/**
	 * Links the current user to the specified provider by redirecting to the link endpoint.
	 * @param {string} provider The provider to link to.
	 */
	async linkLogin(provider: string): Promise<void> {
		const linkKey = await this.#makeLinkTokenRequest(provider);

		const form = document.createElement('form');
		form.method = 'POST';
		form.action = this.#linkEndpoint;
		form.style.display = 'none';

		const providerInput = document.createElement('input');
		providerInput.name = 'provider';
		providerInput.value = provider;
		form.appendChild(providerInput);

		const linkKeyInput = document.createElement('input');
		linkKeyInput.name = 'linkKey';
		linkKeyInput.value = linkKey;
		form.appendChild(linkKeyInput);

		document.body.appendChild(form);
		form.submit();
	}

	/**
	 * Unlinks the current user from the specified provider.
	 * @param {string} loginProvider The login provider to unlink from.
	 * @param {string} providerKey The provider's key for the current user.
	 * @returns {Promise<boolean>} True if the unlink succeeded.
	 */
	async unlinkLogin(loginProvider: string, providerKey: string): Promise<boolean> {
		const request = new Request(this.#unlinkEndpoint, {
			method: 'POST',
			credentials: 'include',
			headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${await this.getLatestToken()}` },
			body: JSON.stringify({ loginProvider, providerKey }),
		});

		const result = await fetch(request);

		if (!result.ok) {
			// Wrap the parsed body in a real Error so consumers using `instanceof Error`
			// or expecting a stack trace get sane behaviour. The original problem-details
			// payload is exposed on `.cause` for callers that want the structured fields.
			const detail = await result.json().catch(() => undefined);
			throw new Error(`Failed to unlink login (${result.status} ${result.statusText})`, { cause: detail });
		}

		await this.signOut();

		return true;
	}

	#handlePeerSignOut() {
		this.#popupCleanup?.();
		this.#session.setValue(undefined);
		this.#isAuthorized.setValue(false);
		location.href = this.#postLogoutRedirectUri;
	}

	/**
	 * Handles a cross-tab message from the `umb:auth` BroadcastChannel.
	 * @param {MessageEvent} evt The message event received from the channel.
	 */
	#handleChannelMessage(evt: MessageEvent) {
		switch (evt.data?.type) {
			case 'authorized': {
				// Apply locally — do NOT call #updateSession which would re-broadcast.
				this.#applyPeerSession(true, () => {
					this.#setSessionLocally(evt.data.expiresIn, evt.data.issuedAt);
					this.#authorizationSignal.next();
				});
				break;
			}
			case 'sessionUpdate':
				// A session this tab no longer holds is re-established, possibly by a sign-in it missed.
				this.#applyPeerSession(!this.#session.getValue(), () => {
					// Peer broadcast already-computed timestamps, so set the session
					// directly. We still go through the `#inSessionUpdateCallback` guard
					// so observers triggered re-entrantly skip a redundant /token call.
					this.#sessionDead = false;
					this.#inSessionUpdateCallback = true;
					try {
						this.#session.setValue({
							accessTokenExpiresAt: evt.data.accessTokenExpiresAt,
							expiresAt: evt.data.expiresAt,
						});
						this.#isAuthorized.setValue(true);
					} finally {
						this.#inSessionUpdateCallback = false;
					}
				});
				break;
			case 'sessionCleared':
				this.#session.setValue(undefined);
				this.#isAuthorized.setValue(false);
				break;
			case 'signedOut':
				this.#handlePeerSignOut();
				break;
			case 'sessionRequest': {
				// Another tab is asking for the current session state (e.g. new tab opening).
				// Only share the session if it is still valid — an expired session would cause
				// the recipient (e.g. a popup) to believe it is already authorized and skip
				// the authorization code exchange.
				if (this.#isSessionValid()) {
					this.#channel.postMessage({ type: 'sessionResponse', session: this.#session.getValue()! });
				}
				break;
			}
		}
	}

	/**
	 * Applies a session received from another tab. A session from a sign-in can belong to another user
	 * than the one the page is bound to, so it is held until that user is known. Sessions arriving while
	 * a sign-in is held wait behind it, so the newest one is applied once the user is confirmed.
	 * @param {boolean} fromSignIn Whether the session may come from a sign-in rather than a refresh of the session in hand.
	 * @param {() => void} apply Applies the session.
	 */
	#applyPeerSession(fromSignIn: boolean, apply: () => void) {
		if (this.#hasUserChanged) {
			// The page is still open, so it has not started over yet: a further sign-in reports the change again
			if (fromSignIn) this.#userChanged.next();
			return;
		}
		if (this.#isBypassed || !this.#boundUser || (!fromSignIn && !this.#confirmingUser)) {
			apply();
			return;
		}

		this.#heldSession = apply;
		this.#confirmingUser ??= this.#confirmSignedInUser();
	}

	async #confirmSignedInUser(): Promise<void> {
		const signedInUser = await this.#lookUpSignedInUser();
		const apply = this.#heldSession;
		this.#heldSession = undefined;
		this.#confirmingUser = undefined;

		if (signedInUser !== undefined && signedInUser === this.#boundUser) {
			apply?.();
			return;
		}

		this.#onUserChanged();
	}

	/**
	 * Looks up the user behind the session cookie, retrying failed attempts.
	 * Deliberately not through the configured API clients: their interceptors hold a request that is
	 * rejected for authorization until the user is signed in, which is what is being decided here.
	 * @returns {Promise<string | undefined>} The unique of the signed-in user, or undefined if it could not be determined.
	 */
	async #lookUpSignedInUser(): Promise<string | undefined> {
		for (const delay of SIGNED_IN_USER_LOOKUP_DELAYS_MS) {
			if (delay) await new Promise((resolve) => setTimeout(resolve, delay));
			try {
				const response = await fetch(`${this.#serverUrl}/umbraco/management/api/v1/user/current`, {
					credentials: 'include',
					headers: { Authorization: 'Bearer [redacted]' },
				});
				if (response.ok) {
					const user = await response.json();
					if (typeof user?.id === 'string') return user.id;
				}
			} catch {
				// A network error may be transient, so try again
			}
		}
		return undefined;
	}

	#onUserChanged() {
		if (this.#hasUserChanged) return;
		this.#hasUserChanged = true;
		this.#heldSession = undefined;
		this.#userChanged.next();
	}

	/**
	 * Sets the in-memory session state without broadcasting.
	 * Use when the caller handles broadcasting separately (e.g. completeAuthorizationRequest).
	 *
	 * Sets #inSessionUpdateCallback around the setValue calls to prevent re-entrant /token
	 * requests triggered by session$ observers firing synchronously (e.g. keepUserLoggedIn=true
	 * with a short expiresIn causes #onSessionExpiring to fire immediately).
	 * @param {number} expiresIn Seconds until the access token expires.
	 * @param {number} issuedAt Unix timestamp (seconds) when the token was issued.
	 */
	#setSessionLocally(expiresIn: number, issuedAt: number) {
		const accessTokenExpiresAt = issuedAt + expiresIn;
		// The access_token lives for 1/4 of the refresh_token lifetime.
		// Multiply to get the full session expiry.
		const expiresAt = issuedAt + expiresIn * TOKEN_EXPIRY_MULTIPLIER;
		this.#sessionDead = false;
		this.#inSessionUpdateCallback = true;
		try {
			this.#session.setValue({ accessTokenExpiresAt, expiresAt });
			this.#isAuthorized.setValue(true);
		} finally {
			this.#inSessionUpdateCallback = false;
		}
	}

	/**
	 * Updates the in-memory session state and broadcasts to other tabs.
	 * @param {number} expiresIn Seconds until the access token expires.
	 * @param {number} issuedAt Unix timestamp (seconds) when the token was issued.
	 */
	#updateSession(expiresIn: number, issuedAt: number) {
		this.#setSessionLocally(expiresIn, issuedAt);
		const session = this.#session.getValue()!;
		this.#channel.postMessage({
			type: 'sessionUpdate',
			accessTokenExpiresAt: session.accessTokenExpiresAt,
			expiresAt: session.expiresAt,
		});
	}

	/**
	 * Asks other tabs for their current session state via BroadcastChannel.
	 * Returns the first response within 300ms, or undefined if no peer responds.
	 * The 300ms window is empirical — long enough for a loaded peer tab to respond
	 * via the event loop, short enough to not noticeably delay login.
	 * @returns {Promise<UmbAuthSession | undefined>} The peer's session, or undefined if none responded.
	 */
	#requestSessionFromPeers(): Promise<UmbAuthSession | undefined> {
		return new Promise((resolve) => {
			const timeout = setTimeout(() => {
				this.#channel.removeEventListener('message', handler);
				resolve(undefined);
			}, 300);

			const handler = (evt: MessageEvent) => {
				if (evt.data?.type === 'sessionResponse' && evt.data.session) {
					clearTimeout(timeout);
					this.#channel.removeEventListener('message', handler);
					resolve(evt.data.session);
				}
			};

			this.#channel.addEventListener('message', handler);
			this.#channel.postMessage({ type: 'sessionRequest' });
		});
	}

	#takeRedirectVerifier(state: string | null): string | undefined {
		const pkceData = sessionStorage.getItem('umb:pkce');
		if (!pkceData) return;

		try {
			const parsed = JSON.parse(pkceData);
			if (parsed.state !== state) return;
			sessionStorage.removeItem('umb:pkce');
			return parsed.codeVerifier;
		} catch {
			sessionStorage.removeItem('umb:pkce');
			return;
		}
	}

	async #resolveVerifier(state: string | null) {
		const channel = sessionStorage.getItem(POPUP_CHANNEL_KEY);
		sessionStorage.removeItem(POPUP_CHANNEL_KEY);

		// A redirect can also have an unrelated opener. Always try its own verifier first.
		const codeVerifier = this.#takeRedirectVerifier(state);
		if (codeVerifier) return { codeVerifier, detachedPopup: false };
		if (window.opener) {
			return { codeVerifier: await this.#requestCodeVerifierFromOpener(state), detachedPopup: false };
		}
		if (channel && state) {
			return { codeVerifier: await this.#requestPopupVerifier(channel, state), detachedPopup: true };
		}
		return { codeVerifier: undefined, detachedPopup: false };
	}

	#requestPopupVerifier(channelName: string, state: string): Promise<string | undefined> {
		return new Promise((resolve) => {
			const channel = new BroadcastChannel(channelName);
			const finish = (verifier?: string) => {
				clearTimeout(timeout);
				channel.close();
				resolve(verifier);
			};
			const timeout = setTimeout(finish, 1500);
			channel.onmessage = (evt) => {
				if (evt.data?.type === 'pkceResponse' && evt.data.state === state) {
					finish(evt.data.codeVerifier);
				}
			};
			channel.postMessage({ type: 'pkceRequest', state });
		});
	}

	/**
	 * Requests the code_verifier from the parent window via postMessage (popup flow).
	 * @param {string | null} state The PKCE state to match against the opener's response.
	 * @returns {Promise<string | undefined>} The code_verifier, or undefined if the opener didn't respond.
	 */
	#requestCodeVerifierFromOpener(state: string | null): Promise<string | undefined> {
		return new Promise((resolve) => {
			if (!window.opener) {
				resolve(undefined);
				return;
			}

			// Short timeout: a real OAuth popup parent responds within milliseconds. Any
			// longer is just a hang for the unrelated-opener case (e.g. an arbitrary
			// `window.open(...)` target that incidentally landed on `oauth_complete`).
			const timeout = setTimeout(() => {
				window.removeEventListener('message', handler);
				resolve(undefined);
			}, 1500);

			const handler = (evt: MessageEvent) => {
				if (evt.origin !== window.location.origin) return;
				if (evt.data?.type === 'pkceResponse' && evt.data?.state === state) {
					clearTimeout(timeout);
					window.removeEventListener('message', handler);
					resolve(evt.data.codeVerifier);
				}
			};

			window.addEventListener('message', handler);

			// Ask the parent for the code_verifier
			window.opener.postMessage({ type: 'pkceRequest', state }, window.location.origin);
		});
	}

	async #makeLinkTokenRequest(provider: string) {
		const request = await fetch(`${this.#linkKeyEndpoint}?provider=${provider}`, {
			credentials: 'include',
			headers: {
				Authorization: `Bearer ${await this.getLatestToken()}`,
				'Content-Type': 'application/json',
			},
		});

		if (!request.ok) {
			throw new Error('Failed to link login');
		}

		return request.json();
	}
}
