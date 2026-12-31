import { UmbCurrentUserDefaultPermissionSourceController } from './current-user-default-permission-source.controller.js';
import { UmbTestCurrentUserDefaultPermissionHostElement } from './current-user-default-permission.test-utils.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import type { Subscription } from '@umbraco-cms/backoffice/external/rxjs';
import {
	UMB_GLOBAL_PERMISSION_TYPE,
	umbPermissionRegistry,
	type UmbPermission,
} from '@umbraco-cms/backoffice/permission';

const READ = 'Test.Thing.Read';
const UPDATE = 'Test.Thing.Update';
const DELETE = 'Test.Thing.Delete';
const OTHER_SOURCE = 'Test.CurrentUserDefaultPermission.Other';

describe('UmbCurrentUserDefaultPermissionSourceController', () => {
	let host: UmbTestCurrentUserDefaultPermissionHostElement;
	let source: UmbCurrentUserDefaultPermissionSourceController;
	let subscription: Subscription;
	let permissions: Array<UmbPermission> | undefined;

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
		umbPermissionRegistry.removeSource(OTHER_SOURCE);
		document.body.innerHTML = '';
	});

	async function createSource() {
		source = new UmbCurrentUserDefaultPermissionSourceController(host);
		await aTimeout(0);
	}

	it('is pending before the current user is known', async () => {
		await createSource();

		expect(permissions).to.be.undefined;
	});

	it('holds checks back until the current user is known', async () => {
		umbPermissionRegistry.setSource(OTHER_SOURCE, [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
		await createSource();
		const results: Array<boolean | undefined> = [];
		const resultSubscription = umbPermissionRegistry
			.permissionDecision(host, { allOf: [READ] })
			.subscribe((result) => results.push(result.permitted));

		host.setDefaultPermissions([UPDATE]);
		resultSubscription.unsubscribe();

		expect(results).to.deep.equal([undefined, true]);
	});

	it("allows the current user's default permissions everywhere", async () => {
		host.setDefaultPermissions([READ, UPDATE]);
		await createSource();

		expect(permissions).to.deep.equal([{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ, UPDATE] }]);
	});

	it("permits the current user's default verbs and nothing else", async () => {
		host.setDefaultPermissions([READ, UPDATE]);
		await createSource();

		expect((await umbPermissionRegistry.getPermissionDecision(host, { allOf: [READ, UPDATE] })).permitted).to.be.true;
		expect((await umbPermissionRegistry.getPermissionDecision(host, { oneOf: [DELETE, READ] })).permitted).to.be.true;
		expect((await umbPermissionRegistry.getPermissionDecision(host, { allOf: [DELETE] })).permitted).to.be.false;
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
