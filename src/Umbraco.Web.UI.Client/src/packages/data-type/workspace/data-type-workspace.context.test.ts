import { UMB_DATA_TYPE_PERMISSION_CREATE, UMB_DATA_TYPE_PERMISSION_UPDATE } from '../permissions/constants.js';
import { UmbDataTypeDetailStore } from '../repository/detail/data-type-detail.store.js';
import { manifests as dataTypeDetailRepositoryManifests } from '../repository/detail/manifests.js';
import { umbDataTypeMockDb } from '../../../../mocks/db/data-type.db.js';
import { UmbDataTypeWorkspaceContext } from './data-type-workspace.context.js';
import { expect } from 'vitest';
import { aTimeout, waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UmbActionEventContext } from '@umbraco-cms/backoffice/action';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';
import {
	UMB_GLOBAL_PERMISSION_TYPE,
	umbPermissionRegistry,
	type UmbPermission,
} from '@umbraco-cms/backoffice/permission';
import type {
	UmbPropertyEditorConfig,
	UmbPropertyEditorSchemaConfigConverter,
} from '@umbraco-cms/backoffice/property-editor';

const SOURCE = 'Test.UmbDataTypeWorkspaceContext.Permissions';

@customElement('umb-test-data-type-workspace-context-permission-host')
class UmbTestHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

// Switches between a new and an existing entity without loading one; only the permissions are under test.
type UmbTestContext = UmbDataTypeWorkspaceContext & { setIsNew(isNew: boolean): void };

describe('UmbDataTypeWorkspaceContext permissions', () => {
	afterEach(() => {
		umbPermissionRegistry.removeSource(SOURCE);
		document.body.innerHTML = '';
	});

	async function createContext(permission: UmbPermission, isNew: boolean) {
		umbPermissionRegistry.setSource(SOURCE, [permission]);
		const host = new UmbTestHostElement();
		document.body.appendChild(host);
		const context = new UmbDataTypeWorkspaceContext(host) as UmbTestContext;
		context.setIsNew(isNew);
		await aTimeout(0);
		return context;
	}

	it('is read-only for an existing entity while update is denied', async () => {
		const context = await createContext(
			{
				type: UMB_GLOBAL_PERMISSION_TYPE,
				allow: [UMB_DATA_TYPE_PERMISSION_CREATE],
				deny: [UMB_DATA_TYPE_PERMISSION_UPDATE],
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
				allow: [UMB_DATA_TYPE_PERMISSION_UPDATE],
				deny: [UMB_DATA_TYPE_PERMISSION_CREATE],
			},
			true,
		);

		expect(context.forbidden.getIsOn()).to.be.true;
	});

	it('is neither read-only nor forbidden while create and update are permitted', async () => {
		const existing = await createContext(
			{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [UMB_DATA_TYPE_PERMISSION_CREATE, UMB_DATA_TYPE_PERMISSION_UPDATE] },
			false,
		);
		const created = await createContext(
			{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [UMB_DATA_TYPE_PERMISSION_CREATE, UMB_DATA_TYPE_PERMISSION_UPDATE] },
			true,
		);

		expect(existing.readOnlyGuard.getPermitted()).to.be.false;
		expect(created.forbidden.getIsOn()).to.be.false;
	});
});

@customElement('umb-test-data-type-workspace-host')
class UmbTestDataTypeWorkspaceHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbActionEventContext(this);
		new UmbDataTypeDetailStore(this);
	}
}

class UmbTestRenamingConverter extends UmbControllerBase implements UmbPropertyEditorSchemaConfigConverter {
	convert(config: UmbPropertyEditorConfig): UmbPropertyEditorConfig {
		return [{ alias: 'newName', value: config.find((x) => x.alias === 'oldName')?.value }];
	}
}

class UmbTestFailingConverter extends UmbControllerBase implements UmbPropertyEditorSchemaConfigConverter {
	convert(): UmbPropertyEditorConfig {
		throw new Error('Test converter failure');
	}
}

const DATA_TYPE_ID = 'data-type-workspace-schema-config-converter-test';

// Three property editors: "From" and "To" name a setting differently and have a converter between them; "Other"
// shares only one setting with "From" and has no converter. A converter that fails is registered for "Failing".
const editor = (name: string, settings: Array<string>) => [
	{
		type: 'propertyEditorSchema',
		alias: `Test.${name}`,
		name: `Test ${name} Schema`,
		meta: {
			defaultPropertyEditorUiAlias: `Test.Ui.${name}`,
			settings: { properties: settings.map((alias) => ({ alias, label: alias, propertyEditorUiAlias: 'Test' })) },
		},
	},
	{
		type: 'propertyEditorUi',
		alias: `Test.Ui.${name}`,
		name: `Test ${name} UI`,
		meta: { label: name, icon: 'icon-test', group: 'common', propertyEditorSchemaAlias: `Test.${name}` },
	},
];

const TEST_MANIFESTS: Array<UmbExtensionManifest> = [
	...dataTypeDetailRepositoryManifests,
	...(editor('From', ['oldName', 'shared']) as Array<UmbExtensionManifest>),
	...(editor('To', ['newName', 'shared']) as Array<UmbExtensionManifest>),
	...(editor('Other', ['shared']) as Array<UmbExtensionManifest>),
	...(editor('Failing', ['newName', 'shared']) as Array<UmbExtensionManifest>),
	{
		type: 'propertyEditorSchemaConfigConverter',
		alias: 'Test.SchemaConfigConverter.FromTo',
		name: 'Test From To Schema Config Converter',
		api: UmbTestRenamingConverter,
		fromPropertyEditorSchemaAlias: 'Test.From',
		forPropertyEditorSchemaAlias: 'Test.To',
	},
	{
		type: 'propertyEditorSchemaConfigConverter',
		alias: 'Test.SchemaConfigConverter.FromFailing',
		name: 'Test From Failing Schema Config Converter',
		api: UmbTestFailingConverter,
		fromPropertyEditorSchemaAlias: 'Test.From',
		forPropertyEditorSchemaAlias: 'Test.Failing',
	},
];

describe('UmbDataTypeWorkspaceContext', () => {
	describe('changing the property editor', () => {
		let host: UmbTestDataTypeWorkspaceHostElement;
		let context: UmbDataTypeWorkspaceContext;

		beforeAll(() => {
			umbExtensionsRegistry.registerMany(TEST_MANIFESTS);
		});

		afterAll(() => {
			umbExtensionsRegistry.unregisterMany(TEST_MANIFESTS.map((x) => x.alias));
		});

		beforeEach(async () => {
			await useMockSet('default');
			umbDataTypeMockDb.create({
				id: DATA_TYPE_ID,
				parent: null,
				name: 'Schema Config Converter Test',
				editorAlias: 'Test.From',
				editorUiAlias: 'Test.Ui.From',
				values: [
					{ alias: 'oldName', value: 42 },
					{ alias: 'shared', value: 'kept' },
				],
				isFolder: false,
				isDeletable: true,
				canIgnoreStartNodes: false,
				flags: [],
				noAccess: false,
			});

			host = new UmbTestDataTypeWorkspaceHostElement();
			document.body.appendChild(host);
			context = new UmbDataTypeWorkspaceContext(host);
			await context.load(DATA_TYPE_ID);
			await waitUntil(() => context.getPropertyEditorSchemaAlias() === 'Test.From', 'The data type did not load');
		});

		afterEach(() => {
			context.destroy();
			document.body.innerHTML = '';
		});

		const values = () => Object.fromEntries((context.getData()?.values ?? []).map((x) => [x.alias, x.value]));

		const changeEditor = async (name: string, expectedAlias: string) => {
			context.setPropertyEditorUiAlias(`Test.Ui.${name}`);
			await waitUntil(
				() => context.getPropertyEditorSchemaAlias() === `Test.${name}` && expectedAlias in values(),
				`The settings for Test.${name} were not applied`,
			);
		};

		it('converts the saved settings for the new property editor', async () => {
			await changeEditor('To', 'newName');

			expect(values()).to.deep.equal({ newName: 42, shared: 'kept' });
		});

		it('restores the saved settings when changed back to the saved property editor', async () => {
			await changeEditor('To', 'newName');
			await changeEditor('From', 'oldName');

			expect(values()).to.deep.equal({ oldName: 42, shared: 'kept' });
		});

		it('converts the saved settings after changing to another property editor first', async () => {
			await changeEditor('Other', 'shared');
			expect(values()).to.deep.equal({ shared: 'kept' });

			await changeEditor('To', 'newName');

			expect(values()).to.deep.equal({ newName: 42, shared: 'kept' });
		});

		it('converts settings changed before the property editor', async () => {
			await context.setPropertyValue('oldName', 7);

			await changeEditor('To', 'newName');

			expect(values()).to.deep.equal({ newName: 7, shared: 'kept' });
		});

		it('carries over settings by name when no converter is registered', async () => {
			await changeEditor('Other', 'shared');

			expect(values()).to.deep.equal({ shared: 'kept' });
		});

		it('carries over settings by name when the converter fails', async () => {
			await changeEditor('Failing', 'shared');

			expect(values()).to.deep.equal({ shared: 'kept' });
		});
	});
});
