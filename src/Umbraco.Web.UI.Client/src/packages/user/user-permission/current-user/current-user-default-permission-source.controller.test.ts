import { UmbCurrentUserDefaultPermissionSourceController } from './current-user-default-permission-source.controller.js';
import { UmbTestCurrentUserDefaultPermissionHostElement } from './current-user-default-permission.test-utils.js';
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

describe('UmbCurrentUserDefaultPermissionSourceController', () => {
	let host: UmbTestCurrentUserDefaultPermissionHostElement;
	let source: UmbCurrentUserDefaultPermissionSourceController;
	let subscription: Subscription;
	let permissions: Array<UmbPermission>;

	beforeEach(() => {
		host = new UmbTestCurrentUserDefaultPermissionHostElement();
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
		source = new UmbCurrentUserDefaultPermissionSourceController(host);
		await aTimeout(0);
	}

	it('sets nothing before the current user is known', async () => {
		await createSource();

		expect(permissions).to.be.empty;
	});

	it("allows the current user's default permissions everywhere", async () => {
		host.setDefaultPermissions([READ, UPDATE]);
		await createSource();

		expect(permissions).to.deep.equal([{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ, UPDATE] }]);
	});

	it("permits the current user's default verbs and nothing else", async () => {
		host.setDefaultPermissions([READ, UPDATE]);
		await createSource();

		expect((await umbPermissionRegistry.getPermissionResult(host, { allOf: [READ, UPDATE] })).permitted).to.be.true;
		expect((await umbPermissionRegistry.getPermissionResult(host, { oneOf: [DELETE, READ] })).permitted).to.be.true;
		expect((await umbPermissionRegistry.getPermissionResult(host, { allOf: [DELETE] })).permitted).to.be.false;
	});

	it('replaces its permissions when the current user changes', async () => {
		host.setDefaultPermissions([READ]);
		await createSource();

		host.setDefaultPermissions([UPDATE]);

		expect(permissions).to.deep.equal([{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [UPDATE] }]);
	});

	it('removes its permissions when destroyed', async () => {
		host.setDefaultPermissions([READ]);
		await createSource();

		source.destroy();

		expect(permissions).to.be.empty;
	});
});
