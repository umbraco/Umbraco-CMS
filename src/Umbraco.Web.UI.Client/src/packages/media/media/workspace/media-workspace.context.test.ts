import { expect } from '@open-wc/testing';
import { manifests as mediaDetailRepositoryManifests } from '../repository/detail/manifests.js';
import { UmbMediaDetailStore } from '../repository/detail/media-detail.store.js';
import { UmbMediaTypeDetailStore } from '../../media-types/repository/detail/media-type-detail.store.js';
import { UmbDataTypeDetailStore } from '../../../data-type/repository/detail/data-type-detail.store.js';
import { UmbDataTypeItemStore } from '../../../data-type/repository/item/data-type-item.store.js';
import { manifests as dataTypeItemManifests } from '../../../data-type/repository/item/manifests.js';
import { UmbMediaWorkspaceContext } from './media-workspace.context.js';
import { UMB_MEDIA_WORKSPACE_VIEW_EDIT_ALIAS } from './constants.js';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UmbActionEventContext } from '@umbraco-cms/backoffice/action';
import { UmbNotificationContext } from '@umbraco-cms/backoffice/notification';
import type { UmbNotificationColor, UmbNotificationOptions } from '@umbraco-cms/backoffice/notification';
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

const MEDIA_ID = 'f2f81a40-c989-4b6b-84e2-057cecd3adc1';
const PROPERTY_ALIAS = 'mediaType1Property1';
const TEST_MANIFESTS = [...mediaDetailRepositoryManifests, ...dataTypeItemManifests];

class UmbTestValidationContextConsumerController extends UmbControllerBase {}

async function consumeValidationContext(host: UmbControllerHostElement): Promise<UmbValidationController> {
	const validation = await new UmbTestValidationContextConsumerController(host)
		.consumeContext(UMB_VALIDATION_CONTEXT, () => {})
		.asPromise();
	if (!validation) throw new Error('Could not resolve the Validation Context of the workspace.');
	return validation;
}

class UmbRecordingNotificationContext extends UmbNotificationContext {
	peeked: Array<{ color: UmbNotificationColor; options: UmbNotificationOptions }> = [];

	override peek(color: UmbNotificationColor, options: UmbNotificationOptions) {
		this.peeked.push({ color, options });
		return super.peek(color, options);
	}
}

@customElement('umb-test-media-workspace-host')
class UmbTestMediaWorkspaceHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	#currentUserContext = new UmbCurrentUserContext(this);
	notificationContext = new UmbRecordingNotificationContext(this);

	constructor() {
		super();
		new UmbMediaDetailStore(this);
		new UmbMediaTypeDetailStore(this);
		new UmbDataTypeDetailStore(this);
		new UmbDataTypeItemStore(this);
		new UmbActionEventContext(this);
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

function addInvalidPropertyMessage(validation: UmbValidationController) {
	validation.messages.addMessage(
		'custom',
		`$.values[${UmbDataPathPropertyValueQuery({ alias: PROPERTY_ALIAS, culture: null, segment: null })}].value`,
		'Value is required',
	);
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

describe('UmbMediaWorkspaceContext validation feedback', () => {
	let hostElement: UmbTestMediaWorkspaceHostElement;
	let context: UmbMediaWorkspaceContext;
	let validation: UmbValidationController;

	before(() => {
		umbExtensionsRegistry.registerMany(TEST_MANIFESTS);
	});

	after(() => {
		umbExtensionsRegistry.unregisterMany(TEST_MANIFESTS.map((m) => m.alias));
	});

	beforeEach(async () => {
		await useMockSet('default');
		hostElement = new UmbTestMediaWorkspaceHostElement();
		document.body.appendChild(hostElement);
		await hostElement.init();
		context = new UmbMediaWorkspaceContext(hostElement);
		await context.load(MEDIA_ID);
		await context.structure.whenLoaded();
		validation = await consumeValidationContext(hostElement);
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	it('routes property validation hints to the media edit view', async () => {
		let hints: Array<UmbHint> = [];
		context.view.hints.hints.subscribe((value) => (hints = value));

		addInvalidPropertyMessage(validation);

		const hint = await waitFor(() => hints.find((x) => x.color === 'invalid'));
		expect(hint, 'a hint is created for the invalid property').to.not.be.undefined;
		expect(hint!.path[0]).to.equal(UMB_MEDIA_WORKSPACE_VIEW_EDIT_ALIAS);
	});

	it('notifies the user when validation prevents a save', async () => {
		addInvalidPropertyMessage(validation);

		let rejected = false;
		await context.requestSave().catch(() => (rejected = true));

		expect(rejected, 'the save is rejected').to.be.true;
		expect(hostElement.notificationContext.peeked).to.have.lengthOf(1);
		expect(hostElement.notificationContext.peeked[0].color).to.equal('danger');
	});
});
