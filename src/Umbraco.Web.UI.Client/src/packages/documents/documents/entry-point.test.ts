import { onInit, onUnload } from './entry-point.js';
import { UMB_DOCUMENT_PERMISSION_READ, UMB_DOCUMENT_PERMISSION_TYPE } from './permissions/constants.js';
import { UmbTestDocumentPermissionHostElement } from './permissions/document-permission.test-utils.js';
import { aTimeout, expect } from '@open-wc/testing';
import type { UmbElement } from '@umbraco-cms/backoffice/element-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { Subscription } from '@umbraco-cms/backoffice/external/rxjs';
import { umbPermissionRegistry, type UmbPermission } from '@umbraco-cms/backoffice/permission';

describe('documents entry point', () => {
	let host: UmbTestDocumentPermissionHostElement;
	let subscription: Subscription;
	let permissions: Array<UmbPermission>;

	beforeEach(() => {
		host = new UmbTestDocumentPermissionHostElement();
		document.body.appendChild(host);
		host.setUser({ fallbackPermissions: [UMB_DOCUMENT_PERMISSION_READ] });
		subscription = umbPermissionRegistry
			.permissionsOfType(UMB_DOCUMENT_PERMISSION_TYPE)
			.subscribe((value) => (permissions = value));
	});

	afterEach(() => {
		onUnload(host as unknown as UmbElement, umbExtensionsRegistry);
		subscription.unsubscribe();
		document.body.innerHTML = '';
	});

	it("sets the current user's document permissions on init", async () => {
		onInit(host as unknown as UmbElement, umbExtensionsRegistry);
		await aTimeout(0);

		expect(permissions).to.deep.equal([{ type: UMB_DOCUMENT_PERMISSION_TYPE, allow: [UMB_DOCUMENT_PERMISSION_READ] }]);
	});

	it("removes the current user's document permissions on unload", async () => {
		onInit(host as unknown as UmbElement, umbExtensionsRegistry);
		await aTimeout(0);

		onUnload(host as unknown as UmbElement, umbExtensionsRegistry);

		expect(permissions).to.be.empty;
	});
});
