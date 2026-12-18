import { UmbUserEntryPointExtensionInitializer } from './user-entry-point-extension-initializer.js';
import { UMB_CURRENT_USER_CONTEXT } from '../current-user.context.token.js';
import { expect } from 'vitest';
import { aTimeout, fixture } from '@open-wc/testing-helpers';
import { customElement, html } from '@umbraco-cms/backoffice/external/lit';
import type { UmbElement } from '@umbraco-cms/backoffice/element-api';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UMB_AUTH_CONTEXT } from '@umbraco-cms/backoffice/auth';
import { UmbExtensionRegistry } from '@umbraco-cms/backoffice/extension-api';
import type { ManifestUserEntryPoint } from '@umbraco-cms/backoffice/extension-registry';
import { UmbBooleanState, UmbObjectState } from '@umbraco-cms/backoffice/observable-api';
import { filter } from '@umbraco-cms/backoffice/external/rxjs';

@customElement('umb-test-user-entry-point-host')
class UmbTestHostElement extends UmbElementMixin(HTMLElement) {}

class UmbTestAuthContext {
	#host: UmbElement;
	#isAuthorized = new UmbBooleanState(false);
	readonly isAuthorized = this.#isAuthorized.asObservable();
	constructor(host: UmbElement) {
		this.#host = host;
	}
	getHostElement() {
		return this.#host;
	}
	setAuthorized(value: boolean) {
		this.#isAuthorized.setValue(value);
	}
}

class UmbTestCurrentUserContext {
	#host: UmbElement;
	#currentUser = new UmbObjectState<{ unique: string } | undefined>(undefined);
	readonly currentUser = this.#currentUser.asObservable().pipe(filter((user) => !!user));
	loadOnDemand = true;
	loadDelayMs = 0;
	failingLoads = 0;
	signedInUser = 'test-user';
	constructor(host: UmbElement) {
		this.#host = host;
	}
	getHostElement() {
		return this.#host;
	}
	#loadPromise?: Promise<void>;
	load() {
		return (this.#loadPromise ??= this.#load().catch((error) => {
			this.#loadPromise = undefined;
			throw error;
		}));
	}
	async #load() {
		const user = this.signedInUser;
		if (this.loadDelayMs) await aTimeout(this.loadDelayMs);
		if (this.failingLoads > 0) {
			this.failingLoads--;
			throw new Error('The current user could not be loaded');
		}
		if (this.loadOnDemand) this.setUser(user);
	}
	invalidate() {
		this.#loadPromise = undefined;
	}
	setUser(unique: string) {
		this.#currentUser.setValue({ unique });
	}
	getUnique() {
		return this.#currentUser.getValue()?.unique;
	}
}

function createManifest(
	alias: string,
	calls: { init: number; unload: number },
	loadDelayMs = 0,
): ManifestUserEntryPoint {
	return {
		type: 'userEntryPoint',
		alias,
		name: alias,
		js: () =>
			new Promise((resolve) =>
				setTimeout(
					() =>
						resolve({
							onInit: () => {
								calls.init++;
							},
							onUnload: () => {
								calls.unload++;
							},
						}),
					loadDelayMs,
				),
			),
	};
}

function createUserReadingManifest(
	alias: string,
	currentUserContext: UmbTestCurrentUserContext,
	seenUsers: Array<string | undefined>,
): ManifestUserEntryPoint {
	return {
		type: 'userEntryPoint',
		alias,
		name: alias,
		js: () =>
			Promise.resolve({
				onInit: () => {
					seenUsers.push(currentUserContext.getUnique());
				},
				onUnload: () => {},
			}),
	};
}

describe('UmbUserEntryPointExtensionInitializer', () => {
	let host: UmbElement;
	let authContext: UmbTestAuthContext;
	let currentUserContext: UmbTestCurrentUserContext;
	let registry: UmbExtensionRegistry<ManifestUserEntryPoint>;
	let calls: { init: number; unload: number };
	let initializer: UmbUserEntryPointExtensionInitializer;

	beforeEach(async () => {
		host = await fixture(html`<umb-test-user-entry-point-host></umb-test-user-entry-point-host>`);
		authContext = new UmbTestAuthContext(host);
		currentUserContext = new UmbTestCurrentUserContext(host);
		host.provideContext(UMB_AUTH_CONTEXT, authContext as never);
		host.provideContext(UMB_CURRENT_USER_CONTEXT, currentUserContext as never);
		registry = new UmbExtensionRegistry();
		calls = { init: 0, unload: 0 };
		initializer = new UmbUserEntryPointExtensionInitializer(host, registry);
	});

	it('does not run onInit before the user is authorized', async () => {
		registry.register(createManifest('Umb.Test.A', calls));
		await aTimeout(50);
		expect(calls.init).to.equal(0);
	});

	it('runs onInit once authorized and the current user is loaded', async () => {
		registry.register(createManifest('Umb.Test.A', calls));
		authContext.setAuthorized(true);
		await aTimeout(50);
		expect(calls.init).to.equal(1);
	});

	it('does not run onInit while the current user has not loaded yet', async () => {
		currentUserContext.loadOnDemand = false;
		registry.register(createManifest('Umb.Test.A', calls));
		authContext.setAuthorized(true);
		await aTimeout(50);
		expect(calls.init).to.equal(0);

		currentUserContext.setUser('late-user');
		await aTimeout(50);
		expect(calls.init).to.equal(1);
	});

	it('runs onInit for a manifest registered after authorization', async () => {
		authContext.setAuthorized(true);
		await aTimeout(50);
		registry.register(createManifest('Umb.Test.Late', calls));
		await aTimeout(50);
		expect(calls.init).to.equal(1);
	});

	it('runs onUnload when the user is deauthorized and onInit again on re-authorization', async () => {
		registry.register(createManifest('Umb.Test.A', calls));
		authContext.setAuthorized(true);
		await aTimeout(50);
		expect(calls.init).to.equal(1);

		authContext.setAuthorized(false);
		await aTimeout(50);
		expect(calls.unload).to.equal(1);

		authContext.setAuthorized(true);
		await aTimeout(50);
		expect(calls.init).to.equal(2);
	});

	it('runs onInit on re-authorization only once the current user for the new session has loaded', async () => {
		const seenUsers: Array<string | undefined> = [];
		registry.register(createUserReadingManifest('Umb.Test.ReadsUser', currentUserContext, seenUsers));
		currentUserContext.loadDelayMs = 30;
		currentUserContext.signedInUser = 'first-user';
		authContext.setAuthorized(true);
		await aTimeout(80);
		expect(seenUsers).to.deep.equal(['first-user']);

		authContext.setAuthorized(false);
		currentUserContext.signedInUser = 'second-user';
		authContext.setAuthorized(true);
		await aTimeout(80);
		expect(seenUsers).to.deep.equal(['first-user', 'second-user']);
	});

	it('fetches the current user again on re-authorization instead of reusing the cached load', async () => {
		const seenUsers: Array<string | undefined> = [];
		registry.register(createUserReadingManifest('Umb.Test.ReadsUser', currentUserContext, seenUsers));
		currentUserContext.signedInUser = 'first-user';
		authContext.setAuthorized(true);
		await aTimeout(50);

		authContext.setAuthorized(false);
		currentUserContext.signedInUser = 'second-user';
		authContext.setAuthorized(true);
		await aTimeout(50);
		expect(seenUsers).to.deep.equal(['first-user', 'second-user']);
	});

	it('does not count a user load that started before authorization was lost', async () => {
		const seenUsers: Array<string | undefined> = [];
		registry.register(createUserReadingManifest('Umb.Test.ReadsUser', currentUserContext, seenUsers));
		currentUserContext.loadDelayMs = 30;
		currentUserContext.signedInUser = 'first-user';
		authContext.setAuthorized(true);
		await aTimeout(10);

		authContext.setAuthorized(false);
		currentUserContext.signedInUser = 'second-user';
		authContext.setAuthorized(true);
		await aTimeout(80);
		expect(seenUsers).to.deep.equal(['second-user']);
	});

	it('runs onInit once on re-authorization when the same user loads again', async () => {
		registry.register(createManifest('Umb.Test.A', calls));
		currentUserContext.loadDelayMs = 30;
		authContext.setAuthorized(true);
		await aTimeout(80);
		expect(calls.init).to.equal(1);

		authContext.setAuthorized(false);
		expect(calls.unload).to.equal(1);
		authContext.setAuthorized(true);
		await aTimeout(80);
		expect(calls.init).to.equal(2);
	});

	it('does not run onInit while the current user fails to load, and runs it once a later load succeeds', async () => {
		const seenUsers: Array<string | undefined> = [];
		registry.register(createUserReadingManifest('Umb.Test.ReadsUser', currentUserContext, seenUsers));
		currentUserContext.setUser('previous-user');
		currentUserContext.signedInUser = 'signed-in-user';
		currentUserContext.failingLoads = 1;
		authContext.setAuthorized(true);
		await aTimeout(50);
		expect(seenUsers, 'onInit ran although the current user failed to load').to.deep.equal([]);

		await currentUserContext.load();
		await aTimeout(50);
		expect(seenUsers).to.deep.equal(['signed-in-user']);
	});

	it('a failed current user load does not become an unhandled rejection', async () => {
		const unhandled: PromiseRejectionEvent[] = [];
		const onUnhandledRejection = (event: PromiseRejectionEvent) => {
			event.preventDefault();
			unhandled.push(event);
		};
		window.addEventListener('unhandledrejection', onUnhandledRejection);
		try {
			registry.register(createManifest('Umb.Test.A', calls));
			currentUserContext.failingLoads = 1;
			authContext.setAuthorized(true);
			await aTimeout(50);
			expect(unhandled, 'the failed load escaped as an unhandled rejection').to.have.lengthOf(0);
		} finally {
			window.removeEventListener('unhandledrejection', onUnhandledRejection);
		}
	});

	it('runs onUnload when the manifest is unregistered while active', async () => {
		registry.register(createManifest('Umb.Test.A', calls));
		authContext.setAuthorized(true);
		await aTimeout(50);
		registry.unregister('Umb.Test.A');
		await aTimeout(50);
		expect(calls.unload).to.equal(1);
	});

	it('does not run onInit again when the current user re-emits during the same session', async () => {
		registry.register(createManifest('Umb.Test.A', calls));
		authContext.setAuthorized(true);
		await aTimeout(50);
		currentUserContext.setUser('test-user-updated');
		await aTimeout(50);
		expect(calls.init).to.equal(1);
	});

	it('does not run onInit if deauthorized while the extension module is still loading', async () => {
		registry.register(createManifest('Umb.Test.Slow', calls, 100));
		authContext.setAuthorized(true);
		await aTimeout(20);
		authContext.setAuthorized(false);
		await aTimeout(200);
		expect(calls.init).to.equal(0);
	});

	it('does not run onInit if the manifest is unregistered while the extension module is still loading', async () => {
		registry.register(createManifest('Umb.Test.Slow', calls, 100));
		authContext.setAuthorized(true);
		await aTimeout(20);
		registry.unregister('Umb.Test.Slow');
		await aTimeout(200);
		expect(calls.init).to.equal(0);
	});

	it('runs onInit once if the manifest is unregistered and registered again while its module is still loading', async () => {
		const manifest = createManifest('Umb.Test.Slow', calls, 100);
		registry.register(manifest);
		authContext.setAuthorized(true);
		await aTimeout(20);
		registry.unregister('Umb.Test.Slow');
		registry.register(manifest);
		await aTimeout(300);
		expect(calls.init).to.equal(1);

		authContext.setAuthorized(false);
		await aTimeout(50);
		expect(calls.unload).to.equal(1);
	});

	it('runs onInit once if the session ends and starts again while the extension module is still loading', async () => {
		registry.register(createManifest('Umb.Test.Slow', calls, 100));
		authContext.setAuthorized(true);
		await aTimeout(20);
		authContext.setAuthorized(false);
		authContext.setAuthorized(true);
		await aTimeout(300);
		expect(calls.init).to.equal(1);

		authContext.setAuthorized(false);
		await aTimeout(50);
		expect(calls.unload).to.equal(1);
	});

	it('does not run onUnload on host destroy (the hook is session-scoped, not host-scoped)', async () => {
		registry.register(createManifest('Umb.Test.A', calls));
		authContext.setAuthorized(true);
		await aTimeout(50);
		expect(calls.init).to.equal(1);

		initializer.destroy();
		await aTimeout(50);
		expect(calls.unload).to.equal(0);
	});

	it('an async onUnload rejection is caught and does not become an unhandled rejection', async () => {
		const unhandled: PromiseRejectionEvent[] = [];
		const onUnhandledRejection = (event: PromiseRejectionEvent) => {
			event.preventDefault();
			unhandled.push(event);
		};
		window.addEventListener('unhandledrejection', onUnhandledRejection);
		try {
			const rejecting: ManifestUserEntryPoint = {
				type: 'userEntryPoint',
				alias: 'Umb.Test.RejectingUnload',
				name: 'Umb.Test.RejectingUnload',
				js: () =>
					Promise.resolve({
						onInit: () => {},
						onUnload: async () => {
							throw new Error('boom');
						},
					}),
			};
			registry.register(rejecting);
			registry.register(createManifest('Umb.Test.Healthy', calls));
			authContext.setAuthorized(true);
			await aTimeout(50);
			expect(calls.init).to.equal(1);

			authContext.setAuthorized(false);
			await aTimeout(50);
			expect(calls.unload).to.equal(1);
			expect(unhandled, 'async onUnload rejection escaped as an unhandled rejection').to.have.length(0);
		} finally {
			window.removeEventListener('unhandledrejection', onUnhandledRejection);
		}
	});

	it('a failing manifest does not prevent a healthy one from initializing', async () => {
		const failing: ManifestUserEntryPoint = {
			type: 'userEntryPoint',
			alias: 'Umb.Test.Failing',
			name: 'Umb.Test.Failing',
			js: () => Promise.reject(new Error('boom')),
		};
		registry.register(failing);
		registry.register(createManifest('Umb.Test.Healthy', calls));
		authContext.setAuthorized(true);
		await aTimeout(50);
		expect(calls.init).to.equal(1);
	});
});
