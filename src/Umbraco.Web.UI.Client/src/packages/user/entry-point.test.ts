import { onInit, onUnload } from './entry-point.js';
import { UmbTestCurrentUserDefaultPermissionHostElement } from './user-permission/current-user/current-user-default-permission.test-utils.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import type { UmbElement } from '@umbraco-cms/backoffice/element-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { Subscription } from '@umbraco-cms/backoffice/external/rxjs';
import {
	UMB_GLOBAL_PERMISSION_TYPE,
	umbPermissionRegistry,
	type UmbPermission,
} from '@umbraco-cms/backoffice/permission';

const VERB = 'Test.UserEntryPoint.Read';

describe('user management entry point', () => {
	let host: UmbTestCurrentUserDefaultPermissionHostElement;
	let subscription: Subscription;
	let permissions: Array<UmbPermission> | undefined;

	beforeEach(() => {
		host = new UmbTestCurrentUserDefaultPermissionHostElement();
		document.body.appendChild(host);
		host.setDefaultPermissions([VERB]);
		subscription = umbPermissionRegistry
			.permissionsOfType(UMB_GLOBAL_PERMISSION_TYPE)
			.subscribe((value) => (permissions = value));
	});

	afterEach(() => {
		onUnload(host as unknown as UmbElement, umbExtensionsRegistry);
		subscription.unsubscribe();
		document.body.innerHTML = '';
	});

	it("allows the current user's default permissions on init", async () => {
		onInit(host as unknown as UmbElement, umbExtensionsRegistry);
		await aTimeout(0);

		expect(permissions).to.deep.include({ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [VERB] });
	});

	it("removes the current user's default permissions on unload", async () => {
		onInit(host as unknown as UmbElement, umbExtensionsRegistry);
		await aTimeout(0);
		expect(permissions).to.deep.include({ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [VERB] });

		onUnload(host as unknown as UmbElement, umbExtensionsRegistry);

		expect(permissions).to.not.deep.include({ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [VERB] });
	});
});
