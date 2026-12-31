import {
	UMB_DOCUMENT_PERMISSION_DELETE,
	UMB_DOCUMENT_PERMISSION_READ,
	UMB_DOCUMENT_PERMISSION_TYPE,
	UMB_DOCUMENT_PERMISSION_UPDATE,
} from '../constants.js';
import { UMB_DOCUMENT_ENTITY_TYPE } from '../../entity.js';
import {
	DOCUMENT_ENTITY_USER_PERMISSION_MANIFESTS,
	UmbTestDocumentPermissionHostElement,
} from '../document-permission.test-utils.js';
import { UmbCurrentUserDocumentPermissionSourceController } from './current-user-document-permission-source.controller.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { umbPermissionRegistry, type UmbPermission } from '@umbraco-cms/backoffice/permission';
import type { Subscription } from '@umbraco-cms/backoffice/external/rxjs';

const READ = UMB_DOCUMENT_PERMISSION_READ;
const UPDATE = UMB_DOCUMENT_PERMISSION_UPDATE;
const DELETE = UMB_DOCUMENT_PERMISSION_DELETE;
const PROPERTY_VALUE_READ = 'Umb.Document.PropertyValue.Read';
const CUSTOM = 'My.Package.Document.Approve';
const CUSTOM_ALIAS = 'My.Package.EntityUserPermission.Document.Approve';

function registerCustomDocumentVerb() {
	umbExtensionsRegistry.register({
		type: 'entityUserPermission',
		alias: CUSTOM_ALIAS,
		name: 'Approve Document User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: { verbs: [CUSTOM] },
	});
}

describe('UmbCurrentUserDocumentPermissionSourceController', () => {
	let host: UmbTestDocumentPermissionHostElement;
	let source: UmbCurrentUserDocumentPermissionSourceController;
	let subscription: Subscription;
	let permissions: Array<UmbPermission> | undefined;

	beforeAll(() => {
		umbExtensionsRegistry.registerMany(DOCUMENT_ENTITY_USER_PERMISSION_MANIFESTS);
	});

	afterAll(() => {
		umbExtensionsRegistry.unregisterMany(DOCUMENT_ENTITY_USER_PERMISSION_MANIFESTS.map((manifest) => manifest.alias));
	});

	beforeEach(() => {
		host = new UmbTestDocumentPermissionHostElement();
		document.body.appendChild(host);
		subscription = umbPermissionRegistry
			.permissionsOfType(UMB_DOCUMENT_PERMISSION_TYPE)
			.subscribe((value) => (permissions = value));
	});

	afterEach(() => {
		subscription.unsubscribe();
		source?.destroy();
		umbExtensionsRegistry.unregister(CUSTOM_ALIAS);
		document.body.innerHTML = '';
	});

	async function createSource() {
		source = new UmbCurrentUserDocumentPermissionSourceController(host);
		await aTimeout(0);
	}

	it('sets nothing before the current user is known', async () => {
		await createSource();

		expect(permissions).to.be.empty;
	});

	it('sets the default permissions as a permission without a document', async () => {
		host.setUser({ fallbackPermissions: [READ, UPDATE] });
		await createSource();

		expect(permissions).to.deep.equal([{ type: UMB_DOCUMENT_PERMISSION_TYPE, allow: [READ, UPDATE] }]);
	});

	it('sets a permission per document that has its own', async () => {
		host.setUser({
			fallbackPermissions: [READ],
			documentPermissions: [
				{ unique: 'products', verbs: [READ, DELETE] },
				{ unique: 'archive', verbs: [READ] },
			],
		});
		await createSource();

		expect(permissions).to.deep.equal([
			{ type: UMB_DOCUMENT_PERMISSION_TYPE, allow: [READ] },
			{ type: UMB_DOCUMENT_PERMISSION_TYPE, meta: { document: { unique: 'products' } }, allow: [READ, DELETE] },
			{ type: UMB_DOCUMENT_PERMISSION_TYPE, meta: { document: { unique: 'archive' } }, allow: [READ] },
		]);
	});

	it('keeps only document verbs', async () => {
		host.setUser({
			fallbackPermissions: [READ, PROPERTY_VALUE_READ],
			documentPermissions: [{ unique: 'products', verbs: [PROPERTY_VALUE_READ, UPDATE] }],
		});
		await createSource();

		expect(permissions?.map((permission) => permission.allow)).to.deep.equal([[READ], [UPDATE]]);
	});

	it('keeps the verbs that packages register for documents', async () => {
		registerCustomDocumentVerb();
		host.setUser({
			fallbackPermissions: [READ, CUSTOM],
			documentPermissions: [{ unique: 'products', verbs: [CUSTOM] }],
		});
		await createSource();

		expect(permissions?.map((permission) => permission.allow)).to.deep.equal([[READ, CUSTOM], [CUSTOM]]);
	});

	it('keeps a verb once a package registers it for documents', async () => {
		host.setUser({ fallbackPermissions: [READ, CUSTOM] });
		await createSource();
		expect(permissions?.[0].allow).to.deep.equal([READ]);

		registerCustomDocumentVerb();

		expect(permissions?.[0].allow).to.deep.equal([READ, CUSTOM]);
	});

	it('drops verbs that no permission registers for documents', async () => {
		host.setUser({
			fallbackPermissions: [READ, CUSTOM],
			documentPermissions: [{ unique: 'products', verbs: [CUSTOM, UPDATE] }],
		});
		await createSource();

		expect(permissions?.map((permission) => permission.allow)).to.deep.equal([[READ], [UPDATE]]);
	});

	it('keeps a document permission without document verbs, so it still replaces the defaults', async () => {
		host.setUser({
			fallbackPermissions: [READ],
			documentPermissions: [{ unique: 'products', verbs: [PROPERTY_VALUE_READ] }],
		});
		await createSource();

		expect(permissions?.[1]).to.deep.equal({
			type: UMB_DOCUMENT_PERMISSION_TYPE,
			meta: { document: { unique: 'products' } },
			allow: [],
		});
	});

	it('ignores permissions that are not document permissions', async () => {
		host.setUser({
			fallbackPermissions: [READ],
			otherPermissions: [{ $type: 'UnknownTypePermissionPresentationModel', verbs: [DELETE] }],
		});
		await createSource();

		expect(permissions).to.have.length(1);
	});

	it('replaces its permissions when the current user changes', async () => {
		host.setUser({ fallbackPermissions: [READ], documentPermissions: [{ unique: 'products', verbs: [READ] }] });
		await createSource();

		host.setUser({ fallbackPermissions: [UPDATE] });

		expect(permissions).to.deep.equal([{ type: UMB_DOCUMENT_PERMISSION_TYPE, allow: [UPDATE] }]);
	});

	it('removes its permissions when destroyed', async () => {
		host.setUser({ fallbackPermissions: [READ] });
		await createSource();

		source.destroy();

		expect(permissions).to.be.empty;
	});
});
