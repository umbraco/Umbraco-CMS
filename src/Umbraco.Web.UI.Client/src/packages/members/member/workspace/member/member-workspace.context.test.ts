import { UMB_MEMBER_ROOT_ENTITY_TYPE } from '../../entity.js';
import { UMB_MEMBER_ROOT_WORKSPACE_PATH } from '../../paths.js';
import { manifests as memberDetailRepositoryManifests } from '../../repository/detail/manifests.js';
import { UmbMemberDetailStore } from '../../repository/detail/member-detail.store.js';
import { UmbMemberTypeDetailStore } from '../../../member-type/repository/detail/member-type-detail.store.js';
import { UmbDataTypeDetailStore } from '../../../../data-type/repository/detail/data-type-detail.store.js';
import { UmbDataTypeItemStore } from '../../../../data-type/repository/item/data-type-item.store.js';
import { manifests as dataTypeItemManifests } from '../../../../data-type/repository/item/manifests.js';
import { UmbMemberWorkspaceContext } from './member-workspace.context.js';
import { UMB_MEMBER_WORKSPACE_VIEW_CONTENT_ALIAS, UMB_MEMBER_WORKSPACE_VIEW_MEMBER_ALIAS } from './constants.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UmbParentEntityContext } from '@umbraco-cms/backoffice/entity';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbActionEventContext } from '@umbraco-cms/backoffice/action';
import { UmbNotificationContext } from '@umbraco-cms/backoffice/notification';
import { UmbCurrentUserContext, UmbCurrentUserStore } from '@umbraco-cms/backoffice/current-user';
import { UmbContextProviderController } from '@umbraco-cms/backoffice/context-api';
import { UMB_APP_LANGUAGE_CONTEXT } from '@umbraco-cms/backoffice/language';
import { UmbArrayState } from '@umbraco-cms/backoffice/observable-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UMB_VALIDATION_CONTEXT, UmbDataPathPropertyValueQuery } from '@umbraco-cms/backoffice/validation';
import type { UmbValidationController } from '@umbraco-cms/backoffice/validation';
import type { UmbControllerHostElement } from '@umbraco-cms/backoffice/controller-api';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';
import type { UmbHint } from '@umbraco-cms/backoffice/hint';

@customElement('umb-test-member-workspace-context-host')
class UmbTestMemberWorkspaceContextHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbMemberWorkspaceContext', () => {
	let host: UmbTestMemberWorkspaceContextHostElement;
	let parentContext: UmbParentEntityContext;
	let context: UmbMemberWorkspaceContext;

	beforeEach(async () => {
		host = new UmbTestMemberWorkspaceContextHostElement();
		document.body.appendChild(host);

		parentContext = new UmbParentEntityContext(host);
		context = new UmbMemberWorkspaceContext(host);
		await aTimeout(0);
	});

	afterEach(() => {
		document.body.removeChild(host);
	});

	it('navigates to the member root once its entity is gone, so a deleted member is not left open', async () => {
		parentContext.setParent({ entityType: UMB_MEMBER_ROOT_ENTITY_TYPE, unique: null });
		await aTimeout(0);

		let path: string | undefined;
		context.observe(context.navigationParentItemPath, (value) => (path = value), null);

		expect(path).to.equal(UMB_MEMBER_ROOT_WORKSPACE_PATH);
	});
});

const MEMBER_ID = '6ff6f75a-c14e-4172-a80b-d3ffcbc37979';
const PROPERTY_ALIAS = 'prop1';
const TEST_MANIFESTS = [...memberDetailRepositoryManifests, ...dataTypeItemManifests];

class UmbTestValidationContextConsumerController extends UmbControllerBase {}

async function consumeValidationContext(host: UmbControllerHostElement): Promise<UmbValidationController> {
	const validation = await new UmbTestValidationContextConsumerController(host)
		.consumeContext(UMB_VALIDATION_CONTEXT, () => {})
		.asPromise();
	if (!validation) throw new Error('Could not resolve the Validation Context of the workspace.');
	return validation;
}

@customElement('umb-test-member-workspace-validation-host')
class UmbTestMemberWorkspaceValidationHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	#currentUserContext = new UmbCurrentUserContext(this);

	constructor() {
		super();
		new UmbMemberDetailStore(this);
		new UmbMemberTypeDetailStore(this);
		new UmbDataTypeDetailStore(this);
		new UmbDataTypeItemStore(this);
		new UmbActionEventContext(this);
		new UmbNotificationContext(this);
		new UmbCurrentUserStore(this);
		const languages = new UmbArrayState([], (x: { unique: string }) => x.unique);
		new UmbContextProviderController(this, UMB_APP_LANGUAGE_CONTEXT, {
			languages: languages.asObservable(),
			getHostElement: () => this,
		} as never);
	}

	async init() {
		await this.#currentUserContext.load();
	}
}

async function waitFor<T>(read: () => T | undefined, timeout = 2000): Promise<T | undefined> {
	const start = Date.now();
	while (Date.now() - start < timeout) {
		const value = read();
		if (value !== undefined) return value;
		await new Promise((resolve) => setTimeout(resolve, 20));
	}
	return undefined;
}

describe('UmbMemberWorkspaceContext validation feedback', () => {
	let host: UmbTestMemberWorkspaceValidationHostElement;
	let context: UmbMemberWorkspaceContext;

	beforeAll(() => {
		umbExtensionsRegistry.registerMany(TEST_MANIFESTS);
	});

	afterAll(() => {
		umbExtensionsRegistry.unregisterMany(TEST_MANIFESTS.map((m) => m.alias));
	});

	beforeEach(async () => {
		await useMockSet('default');
		host = new UmbTestMemberWorkspaceValidationHostElement();
		document.body.appendChild(host);
		await host.init();
		context = new UmbMemberWorkspaceContext(host);
		await context.load(MEMBER_ID);
		await context.structure.whenLoaded();
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	it('routes property validation hints to the member content view', async () => {
		let hints: Array<UmbHint> = [];
		context.view.hints.hints.subscribe((value) => (hints = value));

		const validation = await consumeValidationContext(host);
		validation.messages.addMessage(
			'custom',
			`$.values[${UmbDataPathPropertyValueQuery({ alias: PROPERTY_ALIAS, culture: null, segment: null })}].value`,
			'Value is required',
		);

		const hint = await waitFor(() =>
			hints.find((x) => x.color === 'invalid' && x.path[0] !== UMB_MEMBER_WORKSPACE_VIEW_MEMBER_ALIAS),
		);
		expect(hint, 'a hint is created for the invalid property').to.not.be.undefined;
		expect(hint!.path[0]).to.equal(UMB_MEMBER_WORKSPACE_VIEW_CONTENT_ALIAS);
	});
});
