import { onInit, onUnload } from './entry-point.js';
import { manifests } from './manifests.js';
import { UMB_SERVER_CONTEXT } from './server.context-token.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { UmbContextProviderController } from '@umbraco-cms/backoffice/context-api';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import type { UmbElement } from '@umbraco-cms/backoffice/element-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { of, type Subscription } from '@umbraco-cms/backoffice/external/rxjs';
import {
	UMB_GLOBAL_PERMISSION_TYPE,
	umbPermissionRegistry,
	type UmbPermission,
} from '@umbraco-cms/backoffice/permission';

const DENIED = 'Test.ServerEntryPoint.Denied';

@customElement('umb-test-server-entry-point-host')
class UmbTestServerEntryPointHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbContextProviderController(this, UMB_SERVER_CONTEXT, {
			serverInformation: of({ environmentPermissions: { denied: [DENIED] } }),
			getHostElement: () => this,
		} as unknown as typeof UMB_SERVER_CONTEXT.TYPE);
	}
}

describe('server entry point', () => {
	let host: UmbTestServerEntryPointHostElement;
	let subscription: Subscription;
	let permissions: Array<UmbPermission> | undefined;

	beforeEach(() => {
		host = new UmbTestServerEntryPointHostElement();
		document.body.appendChild(host);
		subscription = umbPermissionRegistry
			.permissionsOfType(UMB_GLOBAL_PERMISSION_TYPE)
			.subscribe((value) => (permissions = value));
	});

	afterEach(() => {
		onUnload(host as unknown as UmbElement, umbExtensionsRegistry);
		subscription.unsubscribe();
		document.body.innerHTML = '';
	});

	const isDenied = () => permissions?.some((permission) => permission.deny?.includes(DENIED));

	it('is a backoffice entry point, so it runs after login', () => {
		const entryPoint = manifests.find((manifest) => manifest.alias === 'Umb.EntryPoint.Server');

		expect(entryPoint?.type).to.equal('backofficeEntryPoint');
		expect((entryPoint as { js?: unknown })?.js).to.include({ onInit, onUnload });
	});

	it("denies the environment's denied verbs on init", async () => {
		onInit(host as unknown as UmbElement, umbExtensionsRegistry);
		await aTimeout(0);

		expect(isDenied()).to.be.true;
	});

	it("removes the environment's denies on unload", async () => {
		onInit(host as unknown as UmbElement, umbExtensionsRegistry);
		await aTimeout(0);
		expect(isDenied()).to.be.true;

		onUnload(host as unknown as UmbElement, umbExtensionsRegistry);

		expect(isDenied()).to.be.false;
	});
});
