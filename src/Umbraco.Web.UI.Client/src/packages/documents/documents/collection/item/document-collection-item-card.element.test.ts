import './document-collection-item-card.element.js';
import type { UmbDocumentCollectionItemCardElement } from './document-collection-item-card.element.js';
import { UmbDocumentCollectionContext } from '../document-collection.context.js';
import type { UmbDocumentCollectionItemModel } from '../types.js';
import { UMB_DOCUMENT_ENTITY_TYPE } from '../../entity.js';
import { UmbDocumentVariantState } from '../../variant-state.js';
import { expect } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbDeselectedEvent, UmbSelectedEvent } from '@umbraco-cms/backoffice/event';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UmbTreeItemOpenEvent } from '@umbraco-cms/backoffice/tree';
import { UmbVariantContext } from '@umbraco-cms/backoffice/variant';

@customElement('umb-test-document-collection-item-card-host')
class UmbTestDocumentCollectionItemCardHostElement extends UmbElementMixin(HTMLElement) {
	collectionContext = new UmbDocumentCollectionContext(this);
	variantContext = new UmbVariantContext(this);
}

const OPEN_BUTTON = '[data-mark="card:open"]';

function makeItem(hasChildren: boolean): UmbDocumentCollectionItemModel {
	return {
		unique: 'item-1',
		entityType: UMB_DOCUMENT_ENTITY_TYPE,
		ancestors: [],
		documentType: { unique: 'page', icon: 'icon-document', alias: 'page' },
		flags: [],
		hasChildren,
		isProtected: false,
		isTrashed: false,
		sortOrder: 0,
		values: [],
		variants: [{ culture: 'en-US', name: 'Item', state: UmbDocumentVariantState.PUBLISHED, flags: [] }],
	};
}

interface CardSetup {
	hasChildren: boolean;
	selectable: boolean;
	selectOnly?: boolean;
	selected?: boolean;
	/** Whether the host of the collection made it select-only, as opposed to a selection being in progress. */
	configuredSelectOnly?: boolean;
}

describe('UmbDocumentCollectionItemCardElement', () => {
	let element: UmbDocumentCollectionItemCardElement;
	let events: Array<string>;

	async function setup({
		hasChildren,
		selectable,
		selectOnly = true,
		selected = false,
		configuredSelectOnly = true,
	}: CardSetup) {
		const host = await fixture<UmbTestDocumentCollectionItemCardHostElement>(html`
			<umb-test-document-collection-item-card-host style="display: block; width: 300px;">
			</umb-test-document-collection-item-card-host>
		`);
		await host.variantContext.setCulture('en-US');
		await host.variantContext.setFallbackCulture('en-US');
		await host.variantContext.setAppCulture('en-US');
		host.collectionContext.setConfig({
			selectionConfiguration: { selectable: true, selectOnly: configuredSelectOnly ? true : undefined },
		});

		element = document.createElement('umb-document-collection-item-card');
		Object.assign(element, { item: makeItem(hasChildren), selectable, selectOnly, selected });
		host.appendChild(element);
		await waitUntil(() => getCard()?.shadowRoot?.querySelector('#name')?.textContent?.includes('Item'), 'no name');

		events = [];
		for (const type of [UmbSelectedEvent.TYPE, UmbDeselectedEvent.TYPE, UmbTreeItemOpenEvent.TYPE]) {
			host.addEventListener(type, (event) => {
				events.push(type);
				if (type === UmbTreeItemOpenEvent.TYPE) {
					const { unique, entityType } = event as UmbTreeItemOpenEvent;
					expect({ unique, entityType }).to.deep.equal({ unique: 'item-1', entityType: UMB_DOCUMENT_ENTITY_TYPE });
				}
			});
		}
	}

	function getCard() {
		return element.shadowRoot?.querySelector('uui-card-content-node');
	}

	function getOpenButton() {
		return element.shadowRoot!.querySelector<HTMLElement>(OPEN_BUTTON);
	}

	/**
	 * Clicks the element the browser hit-tests at the centre of the target, as a pointer would.
	 * @param {Element} target - The element to click the centre of.
	 */
	function clickCentreOf(target: Element) {
		const rect = target.getBoundingClientRect();
		const [x, y] = [rect.left + rect.width / 2, rect.top + rect.height / 2];
		let hit = document.elementFromPoint(x, y);
		while (hit?.shadowRoot) {
			const inner = hit.shadowRoot.elementFromPoint(x, y);
			if (!inner || inner === hit) break;
			hit = inner;
		}
		(hit as HTMLElement).click();
	}

	const clickName = () => clickCentreOf(getCard()!.shadowRoot!.querySelector('#name')!);

	for (const hasChildren of [false, true]) {
		describe(`a pickable item ${hasChildren ? 'with' : 'without'} children`, () => {
			it('is selected by a click on its name', async () => {
				await setup({ hasChildren, selectable: true });
				clickName();
				expect(events).to.deep.equal([UmbSelectedEvent.TYPE]);
			});

			it('is deselected by a click on its name when selected', async () => {
				await setup({ hasChildren, selectable: true, selected: true });
				clickName();
				expect(events).to.deep.equal([UmbDeselectedEvent.TYPE]);
			});
		});
	}

	describe('the open button', () => {
		it('opens a pickable item with children without selecting it', async () => {
			await setup({ hasChildren: true, selectable: true });
			clickCentreOf(getOpenButton()!);
			expect(events).to.deep.equal([UmbTreeItemOpenEvent.TYPE]);
		});

		it('is not rendered for an item without children', async () => {
			await setup({ hasChildren: false, selectable: true });
			expect(getOpenButton()).to.be.null;
		});

		it('is not rendered when select-only merely follows from a selection in progress', async () => {
			await setup({ hasChildren: true, selectable: true, configuredSelectOnly: false });
			expect(getOpenButton()).to.be.null;
		});

		it('is not rendered outside select-only mode', async () => {
			await setup({ hasChildren: true, selectable: true, selectOnly: false, configuredSelectOnly: false });
			expect(getOpenButton()).to.be.null;
		});
	});

	describe('an item that cannot be picked', () => {
		it('opens on a click on its name when it has children', async () => {
			await setup({ hasChildren: true, selectable: false });
			clickName();
			expect(events).to.deep.equal([UmbTreeItemOpenEvent.TYPE]);
			expect(getOpenButton()).to.be.null;
		});

		it('does nothing on a click on its name when it has no children', async () => {
			await setup({ hasChildren: false, selectable: false });
			clickName();
			expect(events).to.deep.equal([]);
		});
	});
});
