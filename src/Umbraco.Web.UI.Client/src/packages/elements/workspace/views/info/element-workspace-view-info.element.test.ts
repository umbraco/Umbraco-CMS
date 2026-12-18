import { UMB_ELEMENT_WORKSPACE_CONTEXT } from '../../constants.js';
import { UMB_ELEMENT_WORKSPACE_PROPERTY_DATASET_CONTEXT } from '../../property-dataset-context/element-workspace-property-dataset-context.token.js';
import { UMB_ELEMENT_PUBLISHING_WORKSPACE_CONTEXT } from '../../../publishing/index.js';
import { UMB_ELEMENT_ENTITY_TYPE } from '../../../entity.js';
import { UmbElementVariantState } from '../../../variant-state.js';
import type { UmbElementVariantModel } from '../../../types.js';
import { UmbElementWorkspaceViewInfoElement } from './element-workspace-view-info.element.js';
import { aTimeout, expect, fixture, html } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import type { UmbConditionConfigBase } from '@umbraco-cms/backoffice/extension-api';
import { UmbConditionBase, umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbArrayState, UmbObjectState, UmbStringState } from '@umbraco-cms/backoffice/observable-api';
import { UMB_SECTION_USER_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/section';
import type { UmbPublishedVariantWithPendingChanges } from '@umbraco-cms/backoffice/content';
import { UmbVariantId } from '@umbraco-cms/backoffice/variant';

/** Stands in for `UmbElementWorkspaceContext`, exposing only the state the info view reads. */
class UmbTestElementWorkspaceContext {
	#host: HTMLElement;

	#ownerContentType = new UmbObjectState<undefined>(undefined);
	readonly structure = { ownerContentType: this.#ownerContentType.asObservable() };

	#unique = new UmbStringState<string | undefined>('element-1');
	readonly unique = this.#unique.asObservable();

	constructor(host: HTMLElement) {
		this.#host = host;
	}

	getHostElement() {
		return this.#host;
	}

	getEntityType() {
		return UMB_ELEMENT_ENTITY_TYPE;
	}
}

/** Stands in for `UmbElementPublishingWorkspaceContext`, exposing only its published pending changes. */
class UmbTestElementPublishingWorkspaceContext {
	#host: HTMLElement;

	#variantsWithChanges = new UmbArrayState<UmbPublishedVariantWithPendingChanges>([], (x) => x.variantId.toString());
	readonly publishedPendingChanges = { variantsWithChanges: this.#variantsWithChanges.asObservable() };

	constructor(host: HTMLElement) {
		this.#host = host;
	}

	getHostElement() {
		return this.#host;
	}

	// The context token only resolves providers that can save and publish.
	saveAndPublish() {}

	setVariantsWithChanges(variantIds: Array<UmbVariantId>) {
		this.#variantsWithChanges.setValue(variantIds.map((variantId) => ({ variantId })));
	}
}

/** Stands in for `UmbElementWorkspacePropertyDatasetContext`, exposing only the current variant. */
class UmbTestElementPropertyDatasetContext {
	#host: HTMLElement;

	#currentVariant = new UmbObjectState<UmbElementVariantModel | undefined>(undefined);
	readonly currentVariant = this.#currentVariant.asObservable();

	constructor(host: HTMLElement) {
		this.#host = host;
	}

	getHostElement() {
		return this.#host;
	}

	getEntityType() {
		return UMB_ELEMENT_ENTITY_TYPE;
	}

	setCurrentVariant(variant: UmbElementVariantModel) {
		this.#currentVariant.setValue(variant);
	}
}

@customElement('umb-test-element-workspace-view-info-host')
// eslint-disable-next-line @typescript-eslint/no-unused-vars
class UmbTestElementWorkspaceViewInfoHostElement extends UmbElementMixin(HTMLElement) {}

// Stands in for the real section permission condition, so the view can render without the current-user stack.
class UmbTestSectionUserPermissionCondition extends UmbConditionBase<UmbConditionConfigBase> {
	constructor(host: UmbControllerHost, args: { config: UmbConditionConfigBase; onChange: () => void }) {
		super(host, args);
		this.permitted = false;
	}
}

function createVariant(state: UmbElementVariantState): UmbElementVariantModel {
	return {
		name: 'Element 1',
		culture: null,
		state,
		createDate: null,
		updateDate: null,
		publishDate: null,
		scheduledPublishDate: null,
		scheduledUnpublishDate: null,
		flags: [],
	};
}

describe('UmbElementWorkspaceViewInfoElement', () => {
	let host: UmbTestElementWorkspaceViewInfoHostElement;
	let element: UmbElementWorkspaceViewInfoElement;
	let publishingContext: UmbTestElementPublishingWorkspaceContext;
	let datasetContext: UmbTestElementPropertyDatasetContext;

	before(() => {
		umbExtensionsRegistry.register({
			type: 'condition',
			name: 'Test Section User Permission Condition',
			alias: UMB_SECTION_USER_PERMISSION_CONDITION_ALIAS,
			api: UmbTestSectionUserPermissionCondition,
		});
	});

	after(() => {
		umbExtensionsRegistry.unregister(UMB_SECTION_USER_PERMISSION_CONDITION_ALIAS);
	});

	beforeEach(async () => {
		host = await fixture(
			html`<umb-test-element-workspace-view-info-host>
				<umb-element-workspace-view-info></umb-element-workspace-view-info>
			</umb-test-element-workspace-view-info-host>`,
		);
		element = host.querySelector('umb-element-workspace-view-info') as UmbElementWorkspaceViewInfoElement;

		host.provideContext(UMB_ELEMENT_WORKSPACE_CONTEXT, new UmbTestElementWorkspaceContext(host) as never);

		publishingContext = new UmbTestElementPublishingWorkspaceContext(host);
		host.provideContext(UMB_ELEMENT_PUBLISHING_WORKSPACE_CONTEXT, publishingContext as never);

		datasetContext = new UmbTestElementPropertyDatasetContext(host);
		host.provideContext(UMB_ELEMENT_WORKSPACE_PROPERTY_DATASET_CONTEXT, datasetContext as never);

		await aTimeout(0);
	});

	async function getStateTag() {
		await element.updateComplete;
		const tag = element.shadowRoot!.querySelector<HTMLElement>('#general-section uui-tag');
		expect(tag, 'state tag').to.exist;
		return tag!;
	}

	it('is defined with its own instance', () => {
		expect(customElements.get('umb-element-workspace-view-info')).to.equal(UmbElementWorkspaceViewInfoElement);
		expect(element).to.be.instanceOf(UmbElementWorkspaceViewInfoElement);
	});

	describe('state tag', () => {
		it('shows a published variant without pending changes as published', async () => {
			datasetContext.setCurrentVariant(createVariant(UmbElementVariantState.PUBLISHED));

			const tag = await getStateTag();
			const term = element.localize.term('content_published');

			expect(tag.getAttribute('label')).to.equal(term);
			expect(tag.textContent?.trim()).to.equal(term);
		});

		it('shows a published variant with pending changes as published with pending changes', async () => {
			datasetContext.setCurrentVariant(createVariant(UmbElementVariantState.PUBLISHED_PENDING_CHANGES));
			publishingContext.setVariantsWithChanges([UmbVariantId.CreateInvariant()]);

			const tag = await getStateTag();
			const term = element.localize.term('content_publishedPendingChanges');

			expect(tag.getAttribute('label')).to.equal(term);
			expect(tag.textContent?.trim()).to.equal(term);
		});

		it('does not show pending changes that belong to another variant', async () => {
			datasetContext.setCurrentVariant(createVariant(UmbElementVariantState.PUBLISHED_PENDING_CHANGES));
			publishingContext.setVariantsWithChanges([new UmbVariantId('da-DK')]);

			const tag = await getStateTag();

			expect(tag.textContent?.trim()).to.equal(element.localize.term('content_published'));
		});

		it('shows a draft variant as unpublished', async () => {
			datasetContext.setCurrentVariant(createVariant(UmbElementVariantState.DRAFT));

			const tag = await getStateTag();
			const term = element.localize.term('content_unpublished');

			expect(tag.getAttribute('label')).to.equal(term);
			expect(tag.textContent?.trim()).to.equal(term);
		});
	});
});
