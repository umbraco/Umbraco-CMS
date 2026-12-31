import { UMB_DOCUMENT_PERMISSION_PUBLISH, UMB_DOCUMENT_PERMISSION_UPDATE } from '../../../permissions/constants.js';
import { UmbDocumentSaveAndPublishWorkspaceAction } from './save-and-publish.action.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { firstValueFrom } from '@umbraco-cms/backoffice/external/rxjs';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UMB_GLOBAL_PERMISSION_TYPE, umbPermissionRegistry } from '@umbraco-cms/backoffice/permission';

const SOURCE = 'Test.SaveAndPublish';
const EVALUATOR_ALIAS = 'Test.SaveAndPublish.Evaluator';
const EVALUATOR_TYPE = 'test-save-and-publish';

@customElement('umb-test-save-and-publish-action-host')
class UmbTestSaveAndPublishActionHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbDocumentSaveAndPublishWorkspaceAction', () => {
	let host: UmbTestSaveAndPublishActionHostElement;
	let action: UmbDocumentSaveAndPublishWorkspaceAction;

	const isDisabled = () => firstValueFrom(action.isDisabled);

	function allow(...verbs: Array<string>) {
		umbPermissionRegistry.setSource(SOURCE, [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: verbs }]);
	}

	beforeEach(() => {
		host = new UmbTestSaveAndPublishActionHostElement();
	});

	afterEach(() => {
		action.destroy();
		umbPermissionRegistry.removeSource(SOURCE);
		umbExtensionsRegistry.unregister(EVALUATOR_ALIAS);
	});

	function createAction() {
		action = new UmbDocumentSaveAndPublishWorkspaceAction(host, { meta: {} as never });
	}

	it('is disabled while nothing permits update and publish', async () => {
		createAction();

		expect(await isDisabled()).to.be.true;
	});

	it('is enabled when update and publish are permitted', async () => {
		allow(UMB_DOCUMENT_PERMISSION_UPDATE, UMB_DOCUMENT_PERMISSION_PUBLISH);
		createAction();

		expect(await isDisabled()).to.be.false;
	});

	it('is disabled when only update is permitted', async () => {
		allow(UMB_DOCUMENT_PERMISSION_UPDATE);
		createAction();

		expect(await isDisabled()).to.be.true;
	});

	it('is disabled when only publish is permitted', async () => {
		allow(UMB_DOCUMENT_PERMISSION_PUBLISH);
		createAction();

		expect(await isDisabled()).to.be.true;
	});

	it('is disabled while the result is undetermined', async () => {
		umbExtensionsRegistry.register({
			type: 'permissionTypeEvaluator',
			alias: EVALUATOR_ALIAS,
			name: EVALUATOR_ALIAS,
			forPermissionType: EVALUATOR_TYPE,
			api: () => new Promise(() => {}),
		});
		umbPermissionRegistry.setSource(SOURCE, [
			{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [UMB_DOCUMENT_PERMISSION_UPDATE, UMB_DOCUMENT_PERMISSION_PUBLISH] },
			{ type: EVALUATOR_TYPE, allow: [UMB_DOCUMENT_PERMISSION_UPDATE] },
		]);
		createAction();
		await aTimeout(0);

		expect(await isDisabled()).to.be.true;
	});

	it('follows the permissions as they change', async () => {
		createAction();

		allow(UMB_DOCUMENT_PERMISSION_UPDATE, UMB_DOCUMENT_PERMISSION_PUBLISH);
		expect(await isDisabled()).to.be.false;

		umbPermissionRegistry.removeSource(SOURCE);
		expect(await isDisabled()).to.be.true;
	});

	it('stops following the permissions once it is destroyed', async () => {
		createAction();
		let enabled = 0;
		action.enable = () => enabled++;
		action.destroy();

		allow(UMB_DOCUMENT_PERMISSION_UPDATE, UMB_DOCUMENT_PERMISSION_PUBLISH);

		expect(enabled).to.equal(0);
	});
});
