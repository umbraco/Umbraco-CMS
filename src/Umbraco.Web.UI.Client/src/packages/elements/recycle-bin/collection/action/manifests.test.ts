import { manifests as elementActionManifests } from './manifests.js';
import { manifest as emptyRecycleBinKindManifest } from '../../../../core/recycle-bin/collection-action/empty-recycle-bin/empty-recycle-bin.collection-action.kind.js';
import { manifests as collectionConditionManifests } from '../../../../core/collection/conditions/manifests.js';
import { manifests as entityTypeConditionManifests } from '../../../../core/entity/entity-type/manifests.js';
import { manifests as elementUserPermissionConditionManifests } from '../../../user-permissions/conditions/manifests.js';
import { UMB_ELEMENT_RECYCLE_BIN_COLLECTION_ALIAS, UMB_ELEMENT_RECYCLE_BIN_ROOT_ENTITY_TYPE } from '../../constants.js';
import { aTimeout, expect, waitUntil } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UmbCurrentUserContext, UmbCurrentUserStore } from '@umbraco-cms/backoffice/current-user';
import { UmbNotificationContext } from '@umbraco-cms/backoffice/notification';
import { UmbEntityContext } from '@umbraco-cms/backoffice/entity';
import { UmbBooleanState, UmbNumberState } from '@umbraco-cms/backoffice/observable-api';
import { UMB_COLLECTION_CONTEXT } from '@umbraco-cms/backoffice/collection';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { UmbExtensionManifestKind } from '@umbraco-cms/backoffice/extension-registry';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';
import { ignoreResizeObserverLoopErrors } from '@umbraco-cms/internal/test-utils';

class UmbTestElementRecycleBinCollectionContext {
	#host: HTMLElement;
	#totalItems = new UmbNumberState(0);
	readonly manifest = { alias: UMB_ELEMENT_RECYCLE_BIN_COLLECTION_ALIAS };
	readonly totalItems = this.#totalItems.asObservable();
	readonly hideCollectionActions = new UmbBooleanState(false).asObservable();

	constructor(host: HTMLElement) {
		this.#host = host;
	}

	getHostElement() {
		return this.#host;
	}

	setTotalItems(value: number) {
		this.#totalItems.setValue(value);
	}
}

@customElement('umb-test-element-recycle-bin-empty-action-host')
class UmbTestElementRecycleBinEmptyActionHostElement extends UmbElementMixin(HTMLElement) {
	currentUserContext = new UmbCurrentUserContext(this);
	entityContext = new UmbEntityContext(this);

	constructor() {
		super();
		new UmbNotificationContext(this);
		new UmbCurrentUserStore(this);
	}

	async init() {
		this.entityContext.setUnique(null);
		this.entityContext.setEntityType(UMB_ELEMENT_RECYCLE_BIN_ROOT_ENTITY_TYPE);
		await this.currentUserContext.load();
	}
}

/**
 * Verifies that the "Empty recycle bin" action for elements is only available
 * when the recycle bin has items, matching the behaviour of the content and
 * media recycle bins.
 */
describe('Element Recycle Bin Empty Collection Action', () => {
	const manifests = [
		emptyRecycleBinKindManifest,
		...collectionConditionManifests,
		...entityTypeConditionManifests,
		...elementUserPermissionConditionManifests,
		...elementActionManifests,
	] as Array<UmbExtensionManifest | UmbExtensionManifestKind>;

	let host: UmbTestElementRecycleBinEmptyActionHostElement;
	let collectionContext: UmbTestElementRecycleBinCollectionContext;
	let bundle: HTMLElement;
	let restoreErrorHandler: () => void;

	const queryAction = () =>
		bundle.shadowRoot
			?.querySelector('umb-extension-with-api-slot')
			?.shadowRoot?.querySelector('umb-collection-action-button');

	before(async () => {
		await useMockSet('userPermissions');
		umbExtensionsRegistry.registerMany(manifests);
	});

	after(() => {
		manifests.forEach((manifest) => umbExtensionsRegistry.unregister(manifest.alias));
	});

	beforeEach(async () => {
		restoreErrorHandler = ignoreResizeObserverLoopErrors();

		host = new UmbTestElementRecycleBinEmptyActionHostElement();
		collectionContext = new UmbTestElementRecycleBinCollectionContext(host);
		document.body.appendChild(host);
		await host.init();

		host.provideContext(UMB_COLLECTION_CONTEXT, collectionContext as never);

		bundle = document.createElement('umb-collection-action-bundle');
		host.appendChild(bundle);

		await aTimeout(200);
	});

	afterEach(() => {
		document.body.innerHTML = '';
		restoreErrorHandler();
	});

	it('is hidden when the recycle bin is empty', () => {
		expect(!!queryAction()).to.be.false;
	});

	it('is shown when the recycle bin has items', async () => {
		collectionContext.setTotalItems(1);
		await waitUntil(() => !!queryAction(), 'the empty recycle bin action did not appear');

		expect(!!queryAction()).to.be.true;
	});

	it('is hidden again when the recycle bin is emptied', async () => {
		collectionContext.setTotalItems(1);
		await waitUntil(() => !!queryAction(), 'the empty recycle bin action did not appear');

		collectionContext.setTotalItems(0);
		await waitUntil(() => !queryAction(), 'the empty recycle bin action did not disappear');
	});
});
