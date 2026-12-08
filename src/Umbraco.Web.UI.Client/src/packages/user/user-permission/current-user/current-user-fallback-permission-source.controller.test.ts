import { UmbCurrentUserFallbackPermissionSourceController } from './current-user-fallback-permission-source.controller.js';
import { UmbTestCurrentUserFallbackPermissionHostElement } from './current-user-fallback-permission.test-utils.js';
import { aTimeout, expect } from '@open-wc/testing';
import type { Subscription } from '@umbraco-cms/backoffice/external/rxjs';
import {
	UMB_GLOBAL_PERMISSION_TYPE,
	umbPermissionRegistry,
	type UmbPermission,
} from '@umbraco-cms/backoffice/permission';

const READ = 'Test.Thing.Read';
const UPDATE = 'Test.Thing.Update';
const DELETE = 'Test.Thing.Delete';

describe('UmbCurrentUserFallbackPermissionSourceController', () => {
	let host: UmbTestCurrentUserFallbackPermissionHostElement;
	let source: UmbCurrentUserFallbackPermissionSourceController;
	let subscription: Subscription;
	let permissions: Array<UmbPermission>;

	beforeEach(() => {
		host = new UmbTestCurrentUserFallbackPermissionHostElement();
		document.body.appendChild(host);
		subscription = umbPermissionRegistry
			.permissionsOfType(UMB_GLOBAL_PERMISSION_TYPE)
			.subscribe((value) => (permissions = value));
	});

	afterEach(() => {
		subscription.unsubscribe();
		source?.destroy();
		document.body.innerHTML = '';
	});

	async function createSource() {
		source = new UmbCurrentUserFallbackPermissionSourceController(host);
		await aTimeout(0);
	}

	it('sets nothing before the current user is known', async () => {
		await createSource();

		expect(permissions).to.be.empty;
	});

	it("allows the current user's default permissions everywhere", async () => {
		host.setFallbackPermissions([READ, UPDATE]);
		await createSource();

		expect(permissions).to.deep.equal([{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ, UPDATE] }]);
	});

	it("permits the current user's default verbs and nothing else", async () => {
		host.setFallbackPermissions([READ, UPDATE]);
		await createSource();

		expect((await umbPermissionRegistry.getPermissionResult(host, { allOf: [READ, UPDATE] })).permitted).to.be.true;
		expect((await umbPermissionRegistry.getPermissionResult(host, { oneOf: [DELETE, READ] })).permitted).to.be.true;
		expect((await umbPermissionRegistry.getPermissionResult(host, { allOf: [DELETE] })).permitted).to.be.false;
	});

	it('replaces its permissions when the current user changes', async () => {
		host.setFallbackPermissions([READ]);
		await createSource();

		host.setFallbackPermissions([UPDATE]);

		expect(permissions).to.deep.equal([{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [UPDATE] }]);
	});

	it('removes its permissions when destroyed', async () => {
		host.setFallbackPermissions([READ]);
		await createSource();

		source.destroy();

		expect(permissions).to.be.empty;
	});
});
