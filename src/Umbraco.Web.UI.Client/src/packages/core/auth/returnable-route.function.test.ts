import { getLoginReturnPath, isReturnableRoute } from './returnable-route.function.js';
import { expect } from '@open-wc/testing';

describe('isReturnableRoute', () => {
	// Only routes behind the auth guard are worth returning to. `upgrade` matters as much as the
	// section routes: when the backend requires an upgrade the client routes there, so login has to
	// come back. The rest render without a session, so returning would show the login screen again.
	const cases: Array<[pathname: string, backofficePath: string, expected: boolean]> = [
		// Back office served at /umbraco
		['/umbraco/section/content/workspace/document/edit/123', '/umbraco', true],
		['/umbraco/upgrade', '/umbraco', true],
		['/umbraco/preview', '/umbraco', true],
		['/umbraco/logout', '/umbraco', false],
		['/umbraco/error', '/umbraco', false],
		['/umbraco/auth-callback', '/umbraco', false],
		['/umbraco/install', '/umbraco', false],
		['/umbraco', '/umbraco', false],
		['/umbraco/', '/umbraco', false],
		// Back office served at the site root, e.g. a separate front-end host
		['/section/content', '/', true],
		['/logout', '/', false],
		['/', '/', false],
	];

	cases.forEach(([pathname, backofficePath, expected]) => {
		it(`${expected ? 'returns to' : 'skips'} ${pathname} (back office at ${backofficePath})`, () => {
			expect(isReturnableRoute(pathname, backofficePath)).to.equal(expected);
		});
	});

	// A section route may legitimately end in a word that also names a boot route; only the
	// top-level segment decides, so the deep link survives.
	it('keeps a deep link whose trailing segment happens to match a boot route', () => {
		expect(isReturnableRoute('/umbraco/section/settings/logviewer/error', '/umbraco')).to.be.true;
	});
});

describe('getLoginReturnPath', () => {
	const at = (path: string) => new URL(path, 'https://example.com');

	it('returns to the current location when it is a returnable route', () => {
		expect(getLoginReturnPath(at('/umbraco/section/content?culture=en'), '/umbraco')).to.equal(
			'/umbraco/section/content?culture=en',
		);
	});

	it('lands on the back office root when the current location is not a returnable route', () => {
		expect(getLoginReturnPath(at('/umbraco'), '/umbraco')).to.be.undefined;
	});

	describe('with an explicit return URL', () => {
		const cases: Array<[location: string, backofficePath: string, expected: string | undefined]> = [
			// Back office routes, other than those that render without a session
			['/umbraco?returnPath=/umbraco/section/settings', '/umbraco', '/umbraco/section/settings'],
			['/umbraco?returnPath=%2Fumbraco%2Fsection%2Fsettings', '/umbraco', '/umbraco/section/settings'],
			['/umbraco?ReturnUrl=%2Fumbraco%2Fsection%2Fmedia', '/umbraco', '/umbraco/section/media'],
			['/umbraco?returnPath=/umbraco/logout', '/umbraco', undefined],
			['/umbraco?returnPath=/umbraco/auth-callback', '/umbraco', undefined],
			['/umbraco?ReturnUrl=/umbraco/error', '/umbraco', undefined],
			['/umbraco?ReturnUrl=/umbraco/install', '/umbraco', undefined],
			// Server endpoints under the back office path
			['/umbraco?returnPath=/umbraco/my-endpoint', '/umbraco', '/umbraco/my-endpoint'],
			[
				'/umbraco?ReturnUrl=%2Fumbraco%2Fmanagement%2Fapi%2Fv1%2Fuser%2Fcurrent',
				'/umbraco',
				'/umbraco/management/api/v1/user/current',
			],
			// Any other path on the site, query and fragment included
			['/umbraco?returnPath=%2Fmy-endpoint%3Fid%3D1%23top', '/umbraco', '/my-endpoint?id=1#top'],
			['/umbraco?returnPath=/umbraco-addon/logout', '/umbraco', '/umbraco-addon/logout'],
			['/umbraco?ReturnUrl=/', '/umbraco', '/'],
			// Destinations on another site, or that can't be parsed, are ignored
			['/umbraco?returnPath=https://evil.example/section/settings', '/umbraco', undefined],
			['/umbraco?returnPath=//evil.example/page', '/umbraco', undefined],
			['/umbraco?returnPath=/.//evil.example/page', '/umbraco', undefined],
			['/umbraco?returnPath=/x/..//evil.example/page', '/umbraco', undefined],
			['/umbraco?returnPath=/%5Cevil.example/page', '/umbraco', undefined],
			['/umbraco?ReturnUrl=javascript:alert(1)', '/umbraco', undefined],
			['/umbraco?ReturnUrl=http://', '/umbraco', undefined],
			['/umbraco?returnPath=http://', '/umbraco', undefined],
			['/umbraco?ReturnUrl=https://%5B', '/umbraco', undefined],
			// Back office served at the site root, where every path is a back office path
			['/?returnPath=/section/settings', '/', '/section/settings'],
			['/?returnPath=/my-endpoint', '/', '/my-endpoint'],
			['/?returnPath=/logout', '/', undefined],
		];

		cases.forEach(([location, backofficePath, expected]) => {
			it(`${expected ? `returns to ${expected}` : 'ignores the return URL'} from ${location} (back office at ${backofficePath})`, () => {
				expect(getLoginReturnPath(at(location), backofficePath)).to.equal(expected);
			});
		});

		it('prefers the ReturnUrl over the returnPath', () => {
			expect(
				getLoginReturnPath(
					at('/umbraco?returnPath=%2Fumbraco%2Fsection%2Fsettings&ReturnUrl=%2Fumbraco%2Fsection%2Fmedia'),
					'/umbraco',
				),
			).to.equal('/umbraco/section/media');
		});

		it('falls back to the current location when the return URL is not allowed', () => {
			expect(getLoginReturnPath(at('/umbraco/section/media?returnPath=/umbraco/logout'), '/umbraco')).to.equal(
				'/umbraco/section/media?returnPath=/umbraco/logout',
			);
		});
	});
});
