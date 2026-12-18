import {
	UMB_DOCUMENT_PERMISSION_CREATE,
	UMB_DOCUMENT_PERMISSION_DELETE,
	UMB_DOCUMENT_PERMISSION_READ,
	UMB_DOCUMENT_PERMISSION_TYPE,
	UMB_DOCUMENT_PERMISSION_UPDATE,
} from './constants.js';
import {
	DOCUMENT_ENTITY_USER_PERMISSION_MANIFESTS,
	UmbTestDocumentPermissionHostElement,
} from './document-permission.test-utils.js';
import { manifests } from './manifests.js';
import { UmbCurrentUserDocumentPermissionSourceController } from './current-user/current-user-document-permission-source.controller.js';
import type { UmbDocumentPermissionMeta } from './types.js';
import { UMB_DOCUMENT_ROOT_ENTITY_TYPE } from '../entity.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import {
	UMB_GLOBAL_PERMISSION_TYPE,
	umbPermissionRegistry,
	type UmbPermission,
	type UmbPermissionConfig,
} from '@umbraco-cms/backoffice/permission';

const CREATE = UMB_DOCUMENT_PERMISSION_CREATE;
const READ = UMB_DOCUMENT_PERMISSION_READ;
const UPDATE = UMB_DOCUMENT_PERMISSION_UPDATE;
const DELETE = UMB_DOCUMENT_PERMISSION_DELETE;
const DOCUMENT_TYPE_CREATE = 'Umb.DocumentType.Create';
const PACKAGE_SOURCE = 'Test.DocumentPermission.Package';
// Stands in for the user management source, which allows the current user's default permissions everywhere.
const USER_DEFAULTS_SOURCE = 'Test.DocumentPermission.UserDefaults';
const UNDECLARED = 'My.Package.Undeclared';
const LOCKED = { title: 'Locked' };
const WRITER = { fallbackPermissions: [READ, UPDATE] };

describe('Document permissions', () => {
	let sourceHost: UmbTestDocumentPermissionHostElement;
	let host: UmbTestDocumentPermissionHostElement;
	let source: UmbCurrentUserDocumentPermissionSourceController;

	beforeAll(() => {
		umbExtensionsRegistry.registerMany(manifests.filter((manifest) => manifest.type === 'permissionTypeEvaluator'));
		umbExtensionsRegistry.registerMany(DOCUMENT_ENTITY_USER_PERMISSION_MANIFESTS);
	});

	afterAll(() => {
		umbExtensionsRegistry.unregisterMany(manifests.map((manifest) => manifest.alias));
		umbExtensionsRegistry.unregisterMany(DOCUMENT_ENTITY_USER_PERMISSION_MANIFESTS.map((manifest) => manifest.alias));
	});

	beforeEach(async () => {
		sourceHost = new UmbTestDocumentPermissionHostElement();
		document.body.appendChild(sourceHost);
		host = new UmbTestDocumentPermissionHostElement().withEntityContext();
		document.body.appendChild(host);
		source = new UmbCurrentUserDocumentPermissionSourceController(sourceHost);
		await aTimeout(0);
	});

	afterEach(() => {
		source.destroy();
		umbPermissionRegistry.removeSource(PACKAGE_SOURCE);
		umbPermissionRegistry.removeSource(USER_DEFAULTS_SOURCE);
		document.body.innerHTML = '';
	});

	function setUser(user: Parameters<UmbTestDocumentPermissionHostElement['setUser']>[0]) {
		sourceHost.setUser(user);
		host.setUser(user);
		umbPermissionRegistry.setSource(USER_DEFAULTS_SOURCE, [
			{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: user.fallbackPermissions ?? [] },
		]);
	}

	function setPackagePermissions(permissions: Array<UmbPermission<UmbDocumentPermissionMeta | undefined>>) {
		umbPermissionRegistry.setSource(PACKAGE_SOURCE, permissions);
	}

	async function permitted(config: UmbPermissionConfig) {
		return (await umbPermissionRegistry.getPermissionDecision(host, config)).permitted;
	}

	it("permits the current user's default verbs on a document", async () => {
		setUser(WRITER);
		host.setDocument('document');

		expect(await permitted({ allOf: [READ, UPDATE] })).to.be.true;
	});

	it('denies a document verb the user is not granted', async () => {
		setUser(WRITER);
		host.setDocument('document');

		expect(await permitted({ allOf: [DELETE] })).to.be.false;
	});

	it('grants a document verb the user is not granted when a global permission allows it', async () => {
		setUser(WRITER);
		setPackagePermissions([{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [DELETE] }]);
		host.setDocument('document');

		expect(await permitted({ allOf: [DELETE] })).to.be.true;
	});

	it('does not involve the document evaluator for a verb no document permission mentions', async () => {
		setUser(WRITER);
		setPackagePermissions([{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [DOCUMENT_TYPE_CREATE] }]);
		const results: Array<boolean | undefined> = [];
		const subscription = umbPermissionRegistry
			.permissionDecision(host, { allOf: [DOCUMENT_TYPE_CREATE] })
			.subscribe((result) => results.push(result.permitted));
		await aTimeout(20);
		subscription.unsubscribe();

		expect(results).to.deep.equal([true]);
	});

	it("applies a document's own permission to it and its descendants", async () => {
		setUser({ fallbackPermissions: [READ, DELETE], documentPermissions: [{ unique: 'restricted', verbs: [READ] }] });
		host.setDocument('child', ['restricted']);

		expect(await permitted({ allOf: [DELETE] })).to.be.false;
	});

	it('denies a verb a package denies on an ancestor, with the reason, until the package removes the deny', async () => {
		setUser(WRITER);
		host.setDocument('child', ['locked']);
		setPackagePermissions([
			{
				type: UMB_DOCUMENT_PERMISSION_TYPE,
				meta: { document: { unique: 'locked' } },
				deny: [UPDATE],
				denyReason: LOCKED,
			},
		]);

		expect(await umbPermissionRegistry.getPermissionDecision(host, { allOf: [UPDATE] })).to.deep.equal({
			permitted: false,
			denyReasons: [LOCKED],
		});

		setPackagePermissions([]);

		expect(await permitted({ allOf: [UPDATE] })).to.be.true;
	});

	it('denies a document verb a global permission denies', async () => {
		setUser(WRITER);
		setPackagePermissions([{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [UPDATE] }]);
		host.setDocument('document');

		expect(await permitted({ allOf: [UPDATE] })).to.be.false;
	});

	it('leaves other verbs to global permissions in a document', async () => {
		setUser(WRITER);
		setPackagePermissions([{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [DOCUMENT_TYPE_CREATE] }]);
		host.setDocument('document');

		expect(await permitted({ allOf: [DOCUMENT_TYPE_CREATE] })).to.be.true;
	});

	it('leaves verbs no document permission mentions to global permissions without an entity context', async () => {
		setUser(WRITER);
		setPackagePermissions([{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [DELETE] }]);
		const withoutEntity = new UmbTestDocumentPermissionHostElement();
		document.body.appendChild(withoutEntity);
		withoutEntity.setUser(WRITER);

		expect((await umbPermissionRegistry.getPermissionDecision(withoutEntity, { allOf: [DELETE] })).permitted).to.be
			.true;
	});

	it('is undetermined until the document is known', async () => {
		setUser(WRITER);
		const results: Array<boolean | undefined> = [];
		const subscription = umbPermissionRegistry
			.permissionDecision(host, { allOf: [READ] })
			.subscribe((result) => results.push(result.permitted));
		await aTimeout(0);

		host.setDocument('document');
		for (let attempt = 0; attempt < 50 && results.length < 2; attempt++) await aTimeout(10);
		subscription.unsubscribe();

		expect(results).to.deep.equal([undefined, true]);
	});

	it("denies document verbs once the current user's permissions are gone", async () => {
		setUser(WRITER);
		host.setDocument('document');
		source.destroy();
		umbPermissionRegistry.removeSource(USER_DEFAULTS_SOURCE);

		expect(await permitted({ allOf: [READ] })).to.be.false;
	});

	describe("with the current user's default permissions allowed everywhere", () => {
		it("denies a default verb on a document whose own permission doesn't have it", async () => {
			setUser({ fallbackPermissions: [READ, DELETE], documentPermissions: [{ unique: 'restricted', verbs: [READ] }] });
			host.setDocument('restricted');

			expect(await permitted({ allOf: [DELETE] })).to.be.false;
			expect(await permitted({ allOf: [READ] })).to.be.true;
		});

		it('denies default verbs outside the start nodes', async () => {
			setUser({ ...WRITER, hasDocumentRootAccess: false, documentStartNodeUniques: ['start'] });
			host.setDocument('outside', ['other']);

			expect(await permitted({ allOf: [READ] })).to.be.false;

			host.setDocument('inside', ['start']);
			expect(await permitted({ allOf: [READ] })).to.be.true;
		});

		it('denies default verbs at the content root without root access', async () => {
			setUser({ fallbackPermissions: [CREATE], hasDocumentRootAccess: false, documentStartNodeUniques: ['start'] });
			host.setEntity(UMB_DOCUMENT_ROOT_ENTITY_TYPE, null);

			expect(await permitted({ allOf: [CREATE] })).to.be.false;
		});

		it('does not let a global allow grant a document verb a document withholds', async () => {
			setUser({ fallbackPermissions: [READ], documentPermissions: [{ unique: 'restricted', verbs: [READ] }] });
			setPackagePermissions([{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [UPDATE] }]);
			host.setDocument('restricted');

			expect(await permitted({ allOf: [UPDATE] })).to.be.true;

			setUser({ fallbackPermissions: [READ, UPDATE], documentPermissions: [{ unique: 'restricted', verbs: [READ] }] });

			expect(await permitted({ allOf: [UPDATE] })).to.be.false;
		});

		it('denies default verbs without an entity context', async () => {
			setUser(WRITER);
			const withoutEntity = new UmbTestDocumentPermissionHostElement();
			document.body.appendChild(withoutEntity);
			withoutEntity.setUser(WRITER);

			expect((await umbPermissionRegistry.getPermissionDecision(withoutEntity, { allOf: [READ] })).permitted).to.be
				.false;
		});

		it('permits a default verb not declared for documents in any document', async () => {
			setUser({
				fallbackPermissions: [READ, UNDECLARED],
				documentPermissions: [{ unique: 'restricted', verbs: [READ] }],
			});
			host.setDocument('restricted');

			expect(await permitted({ allOf: [UNDECLARED] })).to.be.true;
		});
	});
});
