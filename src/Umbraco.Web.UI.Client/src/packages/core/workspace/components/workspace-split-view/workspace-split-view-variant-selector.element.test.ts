import { UMB_WORKSPACE_SPLIT_VIEW_CONTEXT } from './workspace-split-view.context.js';
import { UmbWorkspaceSplitViewVariantSelectorElement } from './workspace-split-view-variant-selector.element.js';
import { expect } from 'vitest';
import { aTimeout, fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { UmbContextProviderController } from '@umbraco-cms/backoffice/context-api';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbBasicState, UmbBooleanState, UmbStringState } from '@umbraco-cms/backoffice/observable-api';
import { UMB_PROPERTY_DATASET_CONTEXT } from '@umbraco-cms/backoffice/property';
import { UmbVariantId } from '@umbraco-cms/backoffice/variant';

@customElement('umb-test-workspace-split-view-variant-selector-host')
class UmbTestHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

/** Just what the variant selector reads from the workspace context. */
class UmbTestWorkspaceContext {
	readonly variantOptions = new UmbBasicState([
		{ culture: null, segment: null, variant: { name: 'Test' } },
	]).asObservable();
	readonly variesByCulture = new UmbBooleanState(false).asObservable();
	readonly variesBySegment = new UmbBooleanState(false).asObservable();
	readonly splitView = { activeVariantsInfo: new UmbBasicState([]).asObservable() };
	readonly readOnlyGuard = { isPermittedForObservableVariants: () => new UmbBasicState([]).asObservable() };
}

class UmbTestSplitViewContext {
	#workspaceContext = new UmbTestWorkspaceContext();

	constructor(private host: HTMLElement) {}

	getHostElement() {
		return this.host;
	}

	getWorkspaceContext() {
		return this.#workspaceContext;
	}
}

class UmbTestDatasetContext {
	readonly name = new UmbStringState('Test').asObservable();

	constructor(private host: HTMLElement) {}

	getHostElement() {
		return this.host;
	}

	getVariantId() {
		return UmbVariantId.CreateInvariant();
	}
}

describe('UmbWorkspaceSplitViewVariantSelectorElement', () => {
	let host: UmbTestHostElement;
	let element: UmbWorkspaceSplitViewVariantSelectorElement;

	const getNameInput = () => element.shadowRoot!.querySelector('#name-input')!;

	beforeEach(async () => {
		host = await fixture<UmbTestHostElement>(
			html`<umb-test-workspace-split-view-variant-selector-host></umb-test-workspace-split-view-variant-selector-host>`,
		);
		new UmbContextProviderController(host, UMB_WORKSPACE_SPLIT_VIEW_CONTEXT, new UmbTestSplitViewContext(host) as any);
		new UmbContextProviderController(host, UMB_PROPERTY_DATASET_CONTEXT, new UmbTestDatasetContext(host) as any);
		element = new UmbWorkspaceSplitViewVariantSelectorElement();
		host.appendChild(element);
		await waitUntil(() => element.shadowRoot?.querySelector('#name-input'), 'The name input did not render');
	});

	it('focuses the name input once it has rendered', async () => {
		await waitUntil(() => element.shadowRoot!.activeElement === getNameInput(), 'The name input was not focused');
	});

	it('does not take focus that was moved elsewhere while the name input was rendering', async () => {
		const button = document.createElement('button');
		host.appendChild(button);
		button.focus();

		await aTimeout(400);

		expect(document.activeElement).to.equal(button);
		expect(element.shadowRoot!.activeElement).to.equal(null);
	});
});
