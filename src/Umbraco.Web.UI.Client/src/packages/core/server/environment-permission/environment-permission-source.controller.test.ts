import { UMB_SERVER_CONTEXT } from '../server.context-token.js';
import { UmbEnvironmentPermissionSourceController } from './environment-permission-source.controller.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { UmbContextProviderController } from '@umbraco-cms/backoffice/context-api';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import type { ServerInformationResponseModel } from '@umbraco-cms/backoffice/external/backend-api';
import type { Subscription } from '@umbraco-cms/backoffice/external/rxjs';
import { UmbObjectState } from '@umbraco-cms/backoffice/observable-api';
import {
	UMB_GLOBAL_PERMISSION_TYPE,
	umbPermissionRegistry,
	type UmbPermission,
} from '@umbraco-cms/backoffice/permission';

const REASON = { title: '#environmentPermissions_deniedTitle', detail: '#environmentPermissions_deniedDetail' };

@customElement('umb-test-environment-permission-host')
class UmbTestEnvironmentPermissionHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	readonly serverInformation = new UmbObjectState<ServerInformationResponseModel | undefined>(undefined);

	constructor() {
		super();
		new UmbContextProviderController(this, UMB_SERVER_CONTEXT, {
			serverInformation: this.serverInformation.asObservable(),
			getHostElement: () => this,
		} as unknown as typeof UMB_SERVER_CONTEXT.TYPE);
	}

	setDenied(denied: Array<string>) {
		this.serverInformation.setValue({ environmentPermissions: { denied } } as ServerInformationResponseModel);
	}
}

describe('UmbEnvironmentPermissionSourceController', () => {
	let host: UmbTestEnvironmentPermissionHostElement;
	let source: UmbEnvironmentPermissionSourceController;
	let subscription: Subscription;
	let permissions: Array<UmbPermission> | undefined;

	beforeEach(() => {
		host = new UmbTestEnvironmentPermissionHostElement();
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
		source = new UmbEnvironmentPermissionSourceController(host);
		await aTimeout(0);
	}

	it('sets nothing before the server information is known', async () => {
		await createSource();

		expect(permissions).to.be.empty;
	});

	it('denies the verbs the environment denies, with a generic reason', async () => {
		host.setDenied(['Umb.Template.Create', 'Umb.PartialView.Delete']);
		await createSource();

		expect(permissions).to.deep.equal([
			{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: ['Umb.Template.Create', 'Umb.PartialView.Delete'], denyReason: REASON },
		]);
	});

	it('sets nothing when the environment denies no verbs', async () => {
		host.setDenied([]);
		await createSource();

		expect(permissions).to.be.empty;
	});

	it('replaces its denies when the server information changes', async () => {
		host.setDenied(['Umb.Template.Create']);
		await createSource();

		host.setDenied(['Umb.Script.Update']);

		expect(permissions).to.deep.equal([
			{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: ['Umb.Script.Update'], denyReason: REASON },
		]);
	});

	it('removes its denies when destroyed', async () => {
		host.setDenied(['Umb.Template.Create']);
		await createSource();

		source.destroy();

		expect(permissions).to.be.empty;
	});
});
