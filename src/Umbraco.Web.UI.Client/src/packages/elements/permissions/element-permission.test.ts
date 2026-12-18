import {
	UMB_ELEMENT_FOLDER_PERMISSION_CREATE,
	UMB_ELEMENT_FOLDER_PERMISSION_READ,
	UMB_ELEMENT_PERMISSION_CREATE,
	UMB_ELEMENT_PERMISSION_DELETE,
	UMB_ELEMENT_PERMISSION_READ,
	UMB_ELEMENT_PERMISSION_UPDATE,
} from './constants.js';
import {
	ELEMENT_ENTITY_USER_PERMISSION_MANIFESTS,
	UmbTestElementPermissionHostElement,
} from './element-permission.test-utils.js';
import { manifests } from './manifests.js';
import { UmbCurrentUserElementPermissionSourceController } from './current-user/current-user-element-permission-source.controller.js';
import { UMB_ELEMENT_ENTITY_TYPE, UMB_ELEMENT_FOLDER_ENTITY_TYPE, UMB_ELEMENT_ROOT_ENTITY_TYPE } from '../entity.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import {
	UMB_GLOBAL_PERMISSION_TYPE,
	umbPermissionRegistry,
	type UmbPermissionConfig,
} from '@umbraco-cms/backoffice/permission';

const READ = UMB_ELEMENT_PERMISSION_READ;
const CREATE = UMB_ELEMENT_PERMISSION_CREATE;
const UPDATE = UMB_ELEMENT_PERMISSION_UPDATE;
const DELETE = UMB_ELEMENT_PERMISSION_DELETE;
const FOLDER_READ = UMB_ELEMENT_FOLDER_PERMISSION_READ;
const FOLDER_CREATE = UMB_ELEMENT_FOLDER_PERMISSION_CREATE;
// Stands in for the user management source, which allows the current user's default permissions everywhere.
const USER_DEFAULTS_SOURCE = 'Test.ElementPermission.UserDefaults';

describe('Element permissions', () => {
	let sourceHost: UmbTestElementPermissionHostElement;
	let host: UmbTestElementPermissionHostElement;
	let source: UmbCurrentUserElementPermissionSourceController;

	beforeAll(() => {
		umbExtensionsRegistry.registerMany(manifests);
		umbExtensionsRegistry.registerMany(ELEMENT_ENTITY_USER_PERMISSION_MANIFESTS);
	});

	afterAll(() => {
		umbExtensionsRegistry.unregisterMany(manifests.map((manifest) => manifest.alias));
		umbExtensionsRegistry.unregisterMany(ELEMENT_ENTITY_USER_PERMISSION_MANIFESTS.map((manifest) => manifest.alias));
	});

	beforeEach(async () => {
		sourceHost = new UmbTestElementPermissionHostElement();
		document.body.appendChild(sourceHost);
		host = new UmbTestElementPermissionHostElement().withEntityContext();
		document.body.appendChild(host);
		source = new UmbCurrentUserElementPermissionSourceController(sourceHost);
		await aTimeout(0);
	});

	afterEach(() => {
		source.destroy();
		umbPermissionRegistry.removeSource(USER_DEFAULTS_SOURCE);
		document.body.innerHTML = '';
	});

	function setUser(user: Parameters<UmbTestElementPermissionHostElement['setUser']>[0]) {
		sourceHost.setUser(user);
		umbPermissionRegistry.setSource(USER_DEFAULTS_SOURCE, [
			{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: user.fallbackPermissions ?? [] },
		]);
	}

	async function permitted(config: UmbPermissionConfig) {
		return (await umbPermissionRegistry.getPermissionDecision(host, config)).permitted;
	}

	it("permits the current user's default element verbs", async () => {
		setUser({ fallbackPermissions: [READ, UPDATE] });
		host.setEntity(UMB_ELEMENT_ENTITY_TYPE, 'element', ['folder']);

		expect(await permitted({ allOf: [READ, UPDATE] })).to.be.true;
		expect(await permitted({ allOf: [DELETE] })).to.be.false;
	});

	it("applies an element's own permission instead of the defaults", async () => {
		setUser({
			fallbackPermissions: [READ, UPDATE, DELETE],
			elementPermissions: [{ unique: 'restricted', verbs: [READ] }],
		});
		host.setEntity(UMB_ELEMENT_ENTITY_TYPE, 'restricted', ['folder']);

		expect(await permitted({ allOf: [DELETE] })).to.be.false;
		expect(await permitted({ allOf: [READ] })).to.be.true;
	});

	it("doesn't let the user's global defaults permit what an element's own permission withholds", async () => {
		setUser({
			fallbackPermissions: [READ, DELETE],
			elementPermissions: [{ unique: 'restricted', verbs: [] }],
		});
		host.setEntity(UMB_ELEMENT_ENTITY_TYPE, 'restricted');

		expect(await permitted({ allOf: [READ] })).to.be.false;
	});

	it("applies a folder's permission to the folders below it", async () => {
		setUser({
			fallbackPermissions: [FOLDER_CREATE],
			elementFolderPermissions: [{ unique: 'restricted', verbs: [FOLDER_READ] }],
		});
		host.setEntity(UMB_ELEMENT_FOLDER_ENTITY_TYPE, 'child', ['restricted']);

		expect(await permitted({ allOf: [FOLDER_CREATE] })).to.be.false;
	});

	it('permits an element verb or a folder verb with oneOf, as the element-or-folder condition did', async () => {
		setUser({ fallbackPermissions: [FOLDER_CREATE] });
		host.setEntity(UMB_ELEMENT_ROOT_ENTITY_TYPE, null);

		expect(await permitted({ oneOf: [CREATE, FOLDER_CREATE] })).to.be.true;
		expect(await permitted({ allOf: [CREATE] })).to.be.false;
	});
});
