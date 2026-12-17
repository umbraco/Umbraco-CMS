import { onInit } from './entry-point.js';
import { UMB_GLOBAL_PERMISSION_TYPE } from './permission/constants.js';
import { umbPermissionRegistry } from './permission/registry/permission.registry.js';
import type { UmbPermission } from './permission/types.js';
import { aTimeout, expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { Subscription } from '@umbraco-cms/backoffice/external/rxjs';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';

const GLOBAL_PERMISSION_ALIAS = 'Test.CoreEntryPoint.GlobalPermission';

@customElement('umb-test-core-entry-point-host')
class UmbTestCoreEntryPointHostElement extends UmbLitElement {}

describe('core entry point', () => {
	let host: UmbTestCoreEntryPointHostElement;
	let subscription: Subscription;
	let permissions: Array<UmbPermission> | undefined;

	beforeEach(async () => {
		host = new UmbTestCoreEntryPointHostElement();
		document.body.appendChild(host);
		await host.updateComplete;
		subscription = umbPermissionRegistry
			.permissionsOfType(UMB_GLOBAL_PERMISSION_TYPE)
			.subscribe((value) => (permissions = value));
		umbExtensionsRegistry.register({
			type: 'globalPermission',
			alias: GLOBAL_PERMISSION_ALIAS,
			name: GLOBAL_PERMISSION_ALIAS,
			meta: { allow: ['Test.Verb'] },
		});
	});

	afterEach(() => {
		subscription.unsubscribe();
		umbExtensionsRegistry.unregister(GLOBAL_PERMISSION_ALIAS);
		document.body.innerHTML = '';
	});

	it('sets the globalPermission manifests as permissions on init', async () => {
		onInit(host, umbExtensionsRegistry);
		await aTimeout(0);

		expect(permissions).to.deep.include({
			type: UMB_GLOBAL_PERMISSION_TYPE,
			allow: ['Test.Verb'],
			deny: undefined,
			denyReason: undefined,
		});
	});
});
