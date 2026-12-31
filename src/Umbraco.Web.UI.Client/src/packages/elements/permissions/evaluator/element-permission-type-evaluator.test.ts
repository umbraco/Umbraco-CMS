import {
	UMB_ELEMENT_FOLDER_PERMISSION_CREATE,
	UMB_ELEMENT_FOLDER_PERMISSION_TYPE,
	UMB_ELEMENT_PERMISSION_DELETE,
	UMB_ELEMENT_PERMISSION_READ,
	UMB_ELEMENT_PERMISSION_TYPE,
} from '../constants.js';
import { UmbTestElementPermissionHostElement } from '../element-permission.test-utils.js';
import type { UmbElementFolderPermissionMeta, UmbElementPermissionMeta } from '../types.js';
import { UMB_ELEMENT_ENTITY_TYPE, UMB_ELEMENT_FOLDER_ENTITY_TYPE, UMB_ELEMENT_ROOT_ENTITY_TYPE } from '../../entity.js';
import { UmbElementPermissionTypeEvaluator } from './element-permission-type-evaluator.js';
import { UmbElementFolderPermissionTypeEvaluator } from './element-folder-permission-type-evaluator.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import type { UmbPermission, UmbPermissionTypeEvaluatorResult } from '@umbraco-cms/backoffice/permission';

const READ = UMB_ELEMENT_PERMISSION_READ;
const DELETE = UMB_ELEMENT_PERMISSION_DELETE;
const FOLDER_CREATE = UMB_ELEMENT_FOLDER_PERMISSION_CREATE;
const LOCKED = { title: 'Locked' };

type Results = Record<string, UmbPermissionTypeEvaluatorResult> | undefined;
type ElementPermission = UmbPermission<UmbElementPermissionMeta>;
type FolderPermission = UmbPermission<UmbElementFolderPermissionMeta>;

const elementDefaults = (...allow: Array<string>): ElementPermission => ({ type: UMB_ELEMENT_PERMISSION_TYPE, allow });
const onElement = (unique: string, permission: Omit<ElementPermission, 'type' | 'meta'>): ElementPermission => ({
	type: UMB_ELEMENT_PERMISSION_TYPE,
	meta: { element: { unique } },
	...permission,
});
const folderDefaults = (...allow: Array<string>): FolderPermission => ({
	type: UMB_ELEMENT_FOLDER_PERMISSION_TYPE,
	allow,
});
const onFolder = (unique: string, permission: Omit<FolderPermission, 'type' | 'meta'>): FolderPermission => ({
	type: UMB_ELEMENT_FOLDER_PERMISSION_TYPE,
	meta: { elementFolder: { unique } },
	...permission,
});

describe('Element permission type evaluators', () => {
	let host: UmbTestElementPermissionHostElement;
	let evaluator: UmbElementPermissionTypeEvaluator | UmbElementFolderPermissionTypeEvaluator | undefined;
	let latest: Results;

	beforeEach(() => {
		host = new UmbTestElementPermissionHostElement().withEntityContext();
		document.body.appendChild(host);
	});

	afterEach(() => {
		evaluator?.destroy();
		evaluator = undefined;
		document.body.innerHTML = '';
	});

	async function evaluateElement(verbs: Array<string>, permissions: Array<ElementPermission>): Promise<Results> {
		const instance = new UmbElementPermissionTypeEvaluator(host);
		evaluator = instance;
		instance.setPermissions(permissions);
		latest = undefined;
		instance.results(verbs).subscribe((results) => (latest = results));
		await aTimeout(0);
		return latest;
	}

	async function evaluateFolder(verbs: Array<string>, permissions: Array<FolderPermission>): Promise<Results> {
		const instance = new UmbElementFolderPermissionTypeEvaluator(host);
		evaluator = instance;
		instance.setPermissions(permissions);
		latest = undefined;
		instance.results(verbs).subscribe((results) => (latest = results));
		await aTimeout(0);
		return latest;
	}

	const element = async (verb: string, permissions: Array<ElementPermission>) =>
		(await evaluateElement([verb], permissions))?.[verb]?.permitted;
	const folder = async (verb: string, permissions: Array<FolderPermission>) =>
		(await evaluateFolder([verb], permissions))?.[verb]?.permitted;

	describe('element permissions', () => {
		it('permits a verb of the defaults', async () => {
			host.setEntity(UMB_ELEMENT_ENTITY_TYPE, 'element');
			expect(await element(READ, [elementDefaults(READ)])).to.be.true;
		});

		it('denies a verb nobody allows', async () => {
			host.setEntity(UMB_ELEMENT_ENTITY_TYPE, 'element');
			expect(await element(DELETE, [elementDefaults(READ)])).to.be.false;
		});

		it("applies an element's own permission instead of the defaults", async () => {
			host.setEntity(UMB_ELEMENT_ENTITY_TYPE, 'restricted', ['folder']);
			expect(await element(DELETE, [elementDefaults(READ, DELETE), onElement('restricted', { allow: [READ] })])).to.be
				.false;
		});

		it("does not apply another element's permission", async () => {
			host.setEntity(UMB_ELEMENT_ENTITY_TYPE, 'other', ['folder']);
			expect(await element(DELETE, [elementDefaults(READ, DELETE), onElement('restricted', { allow: [READ] })])).to.be
				.true;
		});

		it('uses the defaults at the library root', async () => {
			host.setEntity(UMB_ELEMENT_ROOT_ENTITY_TYPE, null);
			expect(await element(DELETE, [elementDefaults(DELETE), onElement('restricted', { allow: [] })])).to.be.true;
		});

		it('denies a verb that a permission without an element denies, with its reason', async () => {
			host.setEntity(UMB_ELEMENT_ENTITY_TYPE, 'element');
			const results = await evaluateElement(
				[READ],
				[elementDefaults(READ), { type: UMB_ELEMENT_PERMISSION_TYPE, deny: [READ], denyReason: LOCKED }],
			);
			expect(results).to.deep.equal({ [READ]: { permitted: false, denyReasons: [LOCKED] } });
		});

		it('answers undefined until the entity is known', async () => {
			expect(await evaluateElement([READ], [elementDefaults(READ)])).to.be.undefined;
		});
	});

	describe('element folder permissions', () => {
		it("applies a folder's permission to everything below it", async () => {
			host.setEntity(UMB_ELEMENT_FOLDER_ENTITY_TYPE, 'child', ['restricted']);
			expect(await folder(FOLDER_CREATE, [folderDefaults(FOLDER_CREATE), onFolder('restricted', { allow: [] })])).to.be
				.false;
		});

		it('uses the nearest folder permission on the path', async () => {
			host.setEntity(UMB_ELEMENT_FOLDER_ENTITY_TYPE, 'child', ['outer', 'inner']);
			const permissions = [
				folderDefaults(),
				onFolder('outer', { allow: [] }),
				onFolder('inner', { allow: [FOLDER_CREATE] }),
			];
			expect(await folder(FOLDER_CREATE, permissions)).to.be.true;
		});

		it('uses the defaults outside the folder', async () => {
			host.setEntity(UMB_ELEMENT_FOLDER_ENTITY_TYPE, 'sibling');
			expect(await folder(FOLDER_CREATE, [folderDefaults(FOLDER_CREATE), onFolder('restricted', { allow: [] })])).to.be
				.true;
		});
	});

	it('denies every verb without an entity context', async () => {
		const noEntityHost = new UmbTestElementPermissionHostElement();
		document.body.appendChild(noEntityHost);
		const instance = new UmbElementPermissionTypeEvaluator(noEntityHost);
		evaluator = instance;
		instance.setPermissions([elementDefaults(READ)]);
		let results: Results;
		instance.results([READ]).subscribe((r) => (results = r));
		await aTimeout(50);
		expect(results).to.deep.equal({ [READ]: { permitted: false } });
	});
});
