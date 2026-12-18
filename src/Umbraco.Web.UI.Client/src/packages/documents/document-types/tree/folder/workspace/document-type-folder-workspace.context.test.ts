import {
	UMB_DOCUMENT_TYPE_PERMISSION_CREATE,
	UMB_DOCUMENT_TYPE_PERMISSION_UPDATE,
} from '../../../permissions/constants.js';
import { UmbDocumentTypeFolderWorkspaceContext } from './document-type-folder-workspace.context.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import {
	UMB_GLOBAL_PERMISSION_TYPE,
	umbPermissionRegistry,
	type UmbPermission,
} from '@umbraco-cms/backoffice/permission';

const SOURCE = 'Test.UmbDocumentTypeFolderWorkspaceContext.Permissions';

@customElement('umb-test-document-type-folder-workspace-context-permission-host')
class UmbTestHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

// Switches between a new and an existing entity without loading one; only the permissions are under test.
type UmbTestContext = UmbDocumentTypeFolderWorkspaceContext & { setIsNew(isNew: boolean): void };

describe('UmbDocumentTypeFolderWorkspaceContext permissions', () => {
	afterEach(() => {
		umbPermissionRegistry.removeSource(SOURCE);
		document.body.innerHTML = '';
	});

	async function createContext(permission: UmbPermission, isNew: boolean) {
		umbPermissionRegistry.setSource(SOURCE, [permission]);
		const host = new UmbTestHostElement();
		document.body.appendChild(host);
		const context = new UmbDocumentTypeFolderWorkspaceContext(host) as UmbTestContext;
		context.setIsNew(isNew);
		await aTimeout(0);
		return context;
	}

	it('is read-only for an existing entity while update is denied', async () => {
		const context = await createContext(
			{
				type: UMB_GLOBAL_PERMISSION_TYPE,
				allow: [UMB_DOCUMENT_TYPE_PERMISSION_CREATE],
				deny: [UMB_DOCUMENT_TYPE_PERMISSION_UPDATE],
			},
			false,
		);

		expect(context.readOnlyGuard.getPermitted()).to.be.true;
		expect(context.forbidden.getIsOn()).to.be.false;
	});

	it('is forbidden for a new entity while create is denied', async () => {
		const context = await createContext(
			{
				type: UMB_GLOBAL_PERMISSION_TYPE,
				allow: [UMB_DOCUMENT_TYPE_PERMISSION_UPDATE],
				deny: [UMB_DOCUMENT_TYPE_PERMISSION_CREATE],
			},
			true,
		);

		expect(context.forbidden.getIsOn()).to.be.true;
	});

	it('is neither read-only nor forbidden while create and update are permitted', async () => {
		const existing = await createContext(
			{
				type: UMB_GLOBAL_PERMISSION_TYPE,
				allow: [UMB_DOCUMENT_TYPE_PERMISSION_CREATE, UMB_DOCUMENT_TYPE_PERMISSION_UPDATE],
			},
			false,
		);
		const created = await createContext(
			{
				type: UMB_GLOBAL_PERMISSION_TYPE,
				allow: [UMB_DOCUMENT_TYPE_PERMISSION_CREATE, UMB_DOCUMENT_TYPE_PERMISSION_UPDATE],
			},
			true,
		);

		expect(existing.readOnlyGuard.getPermitted()).to.be.false;
		expect(created.forbidden.getIsOn()).to.be.false;
	});
});
