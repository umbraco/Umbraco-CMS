import type { UmbPropertyTypeContainerMergedModel } from '../../../types.js';
import { UMB_CONTENT_TYPE_WORKSPACE_CONTEXT } from '../../content-type-workspace.context-token.js';
import type { UmbContentTypeDesignEditorTabElement } from './content-type-design-editor-tab.element.js';
import { UmbContentTypeDesignEditorElement } from './content-type-design-editor.element.js';
import { expect } from 'vitest';
import { fixture, waitUntil } from '@open-wc/testing-helpers';
import { customElement, html } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UmbArrayState, UmbBooleanState } from '@umbraco-cms/backoffice/observable-api';
import type { UmbRouterSlotElement } from '@umbraco-cms/backoffice/router';

@customElement('umb-test-content-type-design-editor-host')
class UmbTestDesignEditorHostElement extends UmbLitElement {
	override render() {
		return html`<slot></slot>`;
	}
}

class UmbTestContentTypeStructure {
	#tabs = new UmbArrayState<UmbPropertyTypeContainerMergedModel>([], (x) => x.key);

	#groups = new UmbArrayState<UmbPropertyTypeContainerMergedModel>([], (x) => x.key);

	#no = new UmbBooleanState(false);

	setTab(id: string, name: string) {
		this.#tabs.setValue([
			{
				key: id,
				ids: [id],
				ownerId: id,
				parentIds: new Set([null]),
				path: [`Tab/${name}`],
				name,
				type: 'Tab',
				sortOrder: 0,
			},
		]);
	}

	mergedContainersOfParentIdAndType(_parentId: string | null, type: string) {
		return (type === 'Tab' ? this.#tabs : this.#groups).asObservable();
	}

	mergedContainersOfId() {
		return this.#groups.asObservablePart((groups) => groups[0]);
	}

	hasPropertyStructuresOfRoot() {
		return this.#no.asObservable();
	}

	hasPropertyStructuresOfGroupIds() {
		return this.#no.asObservable();
	}

	async hasRootContainers() {
		return this.#no.asObservable();
	}
}

class UmbTestContentTypeWorkspaceContext {
	readonly IS_CONTENT_TYPE_WORKSPACE_CONTEXT = true;
	readonly structure = new UmbTestContentTypeStructure();
	// Read-only, so the tab does not render its property editing.
	readonly readOnlyGuard = { permitted: new UmbBooleanState(true).asObservable() };

	#host: UmbLitElement;

	constructor(host: UmbLitElement) {
		this.#host = host;
	}

	getHostElement() {
		return this.#host;
	}

	getEntityType() {
		return 'test-content-type';
	}
}

describe('UmbContentTypeDesignEditorElement', () => {
	let structure: UmbTestContentTypeStructure;
	let element: UmbContentTypeDesignEditorElement;

	const getRouterSlot = () => element.shadowRoot!.querySelector<UmbRouterSlotElement>('umb-router-slot');
	const getTab = () =>
		getRouterSlot()?.shadowRoot?.querySelector<UmbContentTypeDesignEditorTabElement>(
			'umb-content-type-design-editor-tab',
		);

	beforeEach(async () => {
		const host = await fixture<UmbTestDesignEditorHostElement>(
			html`<umb-test-content-type-design-editor-host>
				<umb-router-slot></umb-router-slot>
			</umb-test-content-type-design-editor-host>`,
		);
		const context = new UmbTestContentTypeWorkspaceContext(host);
		structure = context.structure;
		structure.setTab('tab-of-a', 'Content');
		host.provideContext(UMB_CONTENT_TYPE_WORKSPACE_CONTEXT.toString(), context);

		element = new UmbContentTypeDesignEditorElement();
		host.querySelector('umb-router-slot')!.routes = [{ path: '', component: () => element }];
	});

	it('shows the tab of the next content type when it arrives before the first tab is rendered', async () => {
		// Only microtasks, so the next content type arrives while the router is still resolving the tab.
		for (let i = 0; i < 1000 && !getRouterSlot()?.routes?.length; i++) {
			await Promise.resolve();
		}
		expect(getRouterSlot()?.routes, 'the routes should be set').to.not.be.empty;
		expect(getTab(), 'the tab should not be rendered yet').to.not.exist;

		structure.setTab('tab-of-b', 'Content');
		await waitUntil(() => getTab(), 'the tab should be rendered');

		expect(getTab()!.containerId).to.equal('tab-of-b');
	});

	it('shows the tab of the next content type when it arrives after the first tab is rendered', async () => {
		await waitUntil(() => getTab()?.containerId === 'tab-of-a', 'the first tab should be rendered');

		structure.setTab('tab-of-b', 'Content');

		await waitUntil(() => getTab()?.containerId === 'tab-of-b', 'the next tab should be shown');
	});
});
