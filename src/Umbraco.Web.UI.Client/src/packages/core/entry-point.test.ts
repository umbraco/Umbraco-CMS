import { onInit } from './entry-point.js';
import { UMB_GLOBAL_PERMISSION_TYPE } from './permission/constants.js';
import { umbPermissionRegistry } from './permission/registry/permission.registry.js';
import type { UmbPermission } from './permission/types.js';
import { UMB_SERVER_CONTEXT } from './server/server.context-token.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { UmbContextProviderController } from '@umbraco-cms/backoffice/context-api';
import { Observable } from '@umbraco-cms/backoffice/external/rxjs';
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
	let serverInformationSubscriptions: number;

	beforeEach(async () => {
		host = new UmbTestCoreEntryPointHostElement();
		document.body.appendChild(host);
		await host.updateComplete;
		serverInformationSubscriptions = 0;
		new UmbContextProviderController(host, UMB_SERVER_CONTEXT, {
			serverInformation: new Observable((subscriber) => {
				serverInformationSubscriptions++;
				subscriber.next({ environmentPermissions: { denied: ['Test.Denied'] } });
			}),
			getHostElement: () => host,
		} as unknown as typeof UMB_SERVER_CONTEXT.TYPE);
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

	// `onInit` can only run once per page, so one test covers it. It runs before login.
	it('sets the globalPermission manifests as permissions on init, without requesting the server information', async () => {
		onInit(host, umbExtensionsRegistry);
		await aTimeout(0);

		expect(permissions).to.deep.include({
			type: UMB_GLOBAL_PERMISSION_TYPE,
			allow: ['Test.Verb'],
			deny: undefined,
			denyReason: undefined,
		});
		expect(serverInformationSubscriptions).to.equal(0);
	});
});
