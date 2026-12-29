import { UmbDocumentWorkspaceContext } from './document-workspace.context.js';
import { TEST_MANIFESTS, UmbTestDocumentWorkspaceHostElement } from './document-workspace-context.test-utils.js';
import { UMB_DOCUMENT_PERMISSION_CREATE, UMB_DOCUMENT_PERMISSION_UPDATE } from '../../permissions/constants.js';
import { expect } from 'vitest';
import { waitUntil } from '@open-wc/testing-helpers';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UMB_GLOBAL_PERMISSION_TYPE, umbPermissionRegistry } from '@umbraco-cms/backoffice/permission';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';

const INVARIANT_DOCUMENT_ID = 'variant-documents-invariant-document-id';
const INVARIANT_DOCUMENT_TYPE_ID = 'variant-documents-invariant-document-type-id';
const VARIANT_DOCUMENT_ID = 'variant-documents-variant-document-id';

const PARENT_ENTITY = { entityType: 'document', unique: null } as const;
const SOURCE = 'Test.DocumentWorkspacePermission';

describe('UmbDocumentWorkspaceContext (permissions)', () => {
	let hostElement: UmbTestDocumentWorkspaceHostElement;
	let context: UmbDocumentWorkspaceContext;

	beforeAll(() => {
		umbExtensionsRegistry.registerMany(TEST_MANIFESTS);
	});

	afterAll(() => {
		umbExtensionsRegistry.unregisterMany(TEST_MANIFESTS.map((m) => m.alias));
	});

	beforeEach(async () => {
		await useMockSet('documents');
		hostElement = new UmbTestDocumentWorkspaceHostElement();
		document.body.appendChild(hostElement);
		await hostElement.init();
		context = new UmbDocumentWorkspaceContext(hostElement);
	});

	afterEach(() => {
		umbPermissionRegistry.removeSource(SOURCE);
		document.body.innerHTML = '';
	});

	function deny(verb: string) {
		umbPermissionRegistry.setSource(SOURCE, [{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [verb] }]);
	}

	const isReadOnly = () => context.readOnlyGuard.getPermitted();
	const isForbidden = () => context.forbidden.getIsOn();

	it('is not read-only for an existing document the user may update', async () => {
		await context.load(INVARIANT_DOCUMENT_ID);
		await new Promise((resolve) => setTimeout(resolve, 50));

		expect(isReadOnly()).to.be.false;
	});

	it('is read-only for an existing document the user may not update', async () => {
		deny(UMB_DOCUMENT_PERMISSION_UPDATE);
		await context.load(INVARIANT_DOCUMENT_ID);

		await waitUntil(isReadOnly);
		expect(isForbidden()).to.be.false;
	});

	it('is editable again once the user may update the document', async () => {
		deny(UMB_DOCUMENT_PERMISSION_UPDATE);
		await context.load(INVARIANT_DOCUMENT_ID);
		await waitUntil(isReadOnly);

		umbPermissionRegistry.removeSource(SOURCE);

		await waitUntil(() => !isReadOnly());
	});

	it('is read-only again after loading another document', async () => {
		deny(UMB_DOCUMENT_PERMISSION_UPDATE);
		await context.load(INVARIANT_DOCUMENT_ID);
		await waitUntil(isReadOnly);

		await context.load(VARIANT_DOCUMENT_ID);

		await waitUntil(isReadOnly);
	});

	it('is neither forbidden nor read-only for a new document the user may create', async () => {
		await context.create(PARENT_ENTITY, INVARIANT_DOCUMENT_TYPE_ID);
		await new Promise((resolve) => setTimeout(resolve, 50));

		expect(isForbidden()).to.be.false;
		expect(isReadOnly()).to.be.false;
	});

	it('is forbidden for a new document the user may not create', async () => {
		deny(UMB_DOCUMENT_PERMISSION_CREATE);
		await context.create(PARENT_ENTITY, INVARIANT_DOCUMENT_TYPE_ID);

		await waitUntil(isForbidden);
		expect(isReadOnly()).to.be.true;
	});

	it('uses the update verb, not the create verb, once a new document has been replaced by an existing one', async () => {
		deny(UMB_DOCUMENT_PERMISSION_CREATE);
		await context.create(PARENT_ENTITY, INVARIANT_DOCUMENT_TYPE_ID);
		await waitUntil(isForbidden);

		await context.load(INVARIANT_DOCUMENT_ID);

		await waitUntil(() => !isForbidden() && !isReadOnly());
	});
});
