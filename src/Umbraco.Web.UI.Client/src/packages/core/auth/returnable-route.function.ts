/**
 * Client routes worth returning to after a login: the back office proper (`section/:sectionName` —
 * see `UMB_SECTION_PATH_PATTERN`) and the other routes behind the auth guard. Everything else is a
 * boot route (install, logout, error, auth-callback) that either renders without a session — so
 * returning there would just show the login screen again — or isn't a destination at all.
 *
 * Deliberately an allowlist: omitting a returnable route only costs a deep link (the user lands on
 * the back office root), while omitting a session-less one loops the login.
 */
const RETURNABLE_ROUTES = new Set(['section', 'upgrade', 'preview']);

/**
 * Whether a location is somewhere the user should be returned to after logging in.
 * @param {string} pathname The location to test, e.g. `window.location.pathname`.
 * @param {string} backofficePath The configured back-office path, so this holds whether the client
 * is served at "/" or "/umbraco".
 * @returns {boolean} True for the back office's section routes and the other guarded routes.
 */
export function isReturnableRoute(pathname: string, backofficePath: string): boolean {
	const route = pathname.startsWith(backofficePath) ? pathname.slice(backofficePath.length) : pathname;

	const firstSegment = route.split('/').find(Boolean);

	return firstSegment !== undefined && RETURNABLE_ROUTES.has(firstSegment);
}

/**
 * Client routes that render without a session. Returning to one after a login would sign the user
 * straight out again or loop the login, so an explicit return URL may not point at one.
 */
const SESSION_LESS_ROUTES = new Set(['error', 'install', 'logout', 'auth-callback']);

/**
 * Where to return the user after logging in from the given location.
 *
 * A `ReturnUrl` or `returnPath` query parameter names the destination explicitly (see
 * `getRequestedReturnPath`), so a link can take a signed-out user through login to a specific page.
 * Without one, the user returns to the location itself if it is a returnable route.
 * @param {URL} location The location login starts from, e.g. `new URL(window.location.href)`.
 * @param {string} backofficePath The configured back-office path.
 * @returns {string | undefined} The local path to return to, or `undefined` to land on the back office root.
 */
export function getLoginReturnPath(location: URL, backofficePath: string): string | undefined {
	return (
		getRequestedReturnPath(location, backofficePath) ??
		(isReturnableRoute(location.pathname, backofficePath) ? location.pathname + location.search : undefined)
	);
}

/**
 * The destination named by the location's `ReturnUrl` or `returnPath` query parameter. It may be any
 * path on this site, inside or outside the back office, other than a back office route that renders
 * without a session.
 * @param {URL} location The location to read the query parameters from, e.g. `new URL(window.location.href)`.
 * @param {string} backofficePath The configured back-office path.
 * @returns {string | undefined} The local path, or `undefined` if there is none or it is not allowed.
 */
export function getRequestedReturnPath(location: URL, backofficePath: string): string | undefined {
	const requested = location.searchParams.get('ReturnUrl') ?? location.searchParams.get('returnPath');
	if (!requested || !URL.canParse(requested, location.origin)) return undefined;

	const url = new URL(requested, location.origin);
	// Dot segments can resolve a same-origin URL to a protocol-relative path ("/.//host"), which
	// would leave the site once used as a redirect target.
	const isLocalPath = url.origin === location.origin && url.pathname.startsWith('//') === false;
	return isLocalPath && isSessionLessRoute(url.pathname, backofficePath) === false
		? url.pathname + url.search + url.hash
		: undefined;
}

/**
 * Whether a path is a back office route that renders without a session.
 * @param {string} pathname The path to test.
 * @param {string} backofficePath The configured back-office path.
 * @returns {boolean} True for the session-less routes under the back office path.
 */
function isSessionLessRoute(pathname: string, backofficePath: string): boolean {
	const base = backofficePath.replace(/\/+$/, '');
	const isBackOfficePath = base === '' || pathname === base || pathname.startsWith(`${base}/`);
	if (isBackOfficePath === false) return false;

	const firstSegment = pathname.slice(base.length).split('/').find(Boolean);
	return firstSegment !== undefined && SESSION_LESS_ROUTES.has(firstSegment);
}
