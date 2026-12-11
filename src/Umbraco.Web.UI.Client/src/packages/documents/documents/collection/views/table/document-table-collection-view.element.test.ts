import './document-table-collection-view.element.js';
import type { UmbDocumentTableCollectionViewElement } from './document-table-collection-view.element.js';
import type { UmbDocumentCollectionItemModel } from '../../types.js';
import { UMB_DOCUMENT_ENTITY_TYPE } from '../../../entity.js';
import { UmbDocumentVariantState } from '../../../variant-state.js';
import { expect, fixture, html, waitUntil } from '@open-wc/testing';
import { customElement, type PropertyValues } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UmbDefaultCollectionContext } from '@umbraco-cms/backoffice/collection';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UmbValueSummaryDefaultApi, UmbValueSummaryElementBase } from '@umbraco-cms/backoffice/value-summary';
import { UmbVariantContext } from '@umbraco-cms/backoffice/variant';
import { UmbDeselectedEvent, UmbSelectedEvent } from '@umbraco-cms/backoffice/event';
import {
	UmbTableDeselectedEvent,
	UmbTableSelectedEvent,
	type UmbTableElement,
} from '@umbraco-cms/backoffice/components';

@customElement('umb-test-document-collection-host')
class UmbTestDocumentCollectionHostElement extends UmbElementMixin(HTMLElement) {
	collectionContext = new UmbDefaultCollectionContext(this, '');
	variantContext = new UmbVariantContext(this);
}

customElements.define(
	'umb-test-slotted-text',
	class extends HTMLElement {
		constructor() {
			super();
			this.attachShadow({ mode: 'open' }).innerHTML = '<slot></slot>';
		}
	},
);

const renderedSummaries = new Set<Element>();

@customElement('umb-test-long-text-value-summary')
class UmbTestLongTextValueSummaryElement extends UmbValueSummaryElementBase<string> {
	override render() {
		return html`<umb-test-slotted-text>Summary: ${this._value}</umb-test-slotted-text>`;
	}

	override updated(changedProperties: PropertyValues) {
		super.updated(changedProperties);
		if (this._value) renderedSummaries.add(this);
	}
}

@customElement('umb-test-hidden-text-value-summary')
class UmbTestHiddenTextValueSummaryElement extends UmbTestLongTextValueSummaryElement {
	override render() {
		return html`<style>
				span {
					color: inherit;
				}
			</style>
			<span hidden>Hidden helper</span><svg><title>Icon name</title></svg>${super.render()}`;
	}
}

const TEST_VALUE_TYPE = 'Umb.Test.LongText';
const TEST_HIDDEN_TEXT_VALUE_TYPE = 'Umb.Test.HiddenText';
const LONG_NAME = 'A document name that is long enough to fill the whole table on its own '.repeat(4).trim();
const LONG_SUBTITLE = 'A subtitle long enough to wrap '.repeat(6).trim();

function makeItem(unique: string, name: string, subtitle: string, editorAlias = ''): UmbDocumentCollectionItemModel {
	return {
		unique,
		entityType: UMB_DOCUMENT_ENTITY_TYPE,
		ancestors: [],
		documentType: { unique: 'page', icon: 'icon-document', alias: 'page' },
		flags: [],
		hasChildren: false,
		isProtected: false,
		isTrashed: false,
		sortOrder: 0,
		values: [{ alias: 'subtitle', value: subtitle, editorAlias }],
		variants: [{ culture: 'en-US', name, state: UmbDocumentVariantState.PUBLISHED, flags: [] }],
	};
}

describe('UmbDocumentTableCollectionViewElement', () => {
	let host: UmbTestDocumentCollectionHostElement;
	let element: UmbDocumentTableCollectionViewElement;

	beforeEach(async () => {
		host = await fixture(html`
			<umb-test-document-collection-host style="display: block; width: 1200px;">
				<umb-document-table-collection-view></umb-document-table-collection-view>
			</umb-test-document-collection-host>
		`);
		element = host.querySelector('umb-document-table-collection-view')!;
		await host.variantContext.setCulture('en-US');
		await host.variantContext.setFallbackCulture('en-US');
		await host.variantContext.setAppCulture('en-US');
		host.collectionContext.setConfig({
			userDefinedProperties: [{ alias: 'subtitle', header: 'Subtitle', isSystem: 0 }],
		});
	});

	async function render(items: Array<UmbDocumentCollectionItemModel>) {
		host.collectionContext['_items'].setValue(items);
		await waitUntil(
			() => getCells('umb-document-table-column-name').every((cell) => cell.shadowRoot?.textContent?.trim()),
			'the names did not render',
		);
		await waitUntil(
			() => getCells('umb-document-table-column-property-value').length === items.length,
			'the property values did not render',
		);
	}

	function getCells(elementName: string): Array<HTMLElement> {
		const table = element.shadowRoot?.querySelector('umb-table');
		return Array.from(table?.shadowRoot?.querySelectorAll<HTMLElement>(elementName) ?? []);
	}

	function getTextRects(columnElement: HTMLElement) {
		const rects: Array<DOMRect> = [];
		const visit = (node: Node) => {
			if (node.nodeType === Node.TEXT_NODE) {
				const range = document.createRange();
				range.selectNodeContents(node);
				rects.push(...Array.from(range.getClientRects()).filter((rect) => rect.width > 0));
				return;
			}
			if (node instanceof Element && node.shadowRoot) node.shadowRoot.childNodes.forEach(visit);
			node.childNodes.forEach(visit);
		};
		visit(columnElement);
		return rects;
	}

	it('gives a property value the width it needs when the table has room, even next to a long name', async () => {
		await render([makeItem('1', LONG_NAME, 'Quarterly results 2026')]);

		const [value] = getCells('umb-document-table-column-property-value');
		const cell = value.closest('uui-table-cell')!.getBoundingClientRect();
		const rects = getTextRects(value);
		const lineTops = new Set(rects.map((rect) => Math.round(rect.top)));
		expect(lineTops.size, 'lines').to.equal(1);
		expect(Math.min(...rects.map((rect) => rect.left))).to.be.at.least(Math.floor(cell.left));
		expect(Math.max(...rects.map((rect) => rect.right))).to.be.at.most(Math.ceil(cell.right));
	});

	it('wraps a long name across the whole width of its column', async () => {
		await render([makeItem('1', LONG_NAME, 'Quarterly results 2026')]);

		const [name] = getCells('umb-document-table-column-name');
		const cell = name.closest('uui-table-cell')!;
		const contentRight = cell.getBoundingClientRect().right - parseFloat(getComputedStyle(cell).paddingRight);
		const rects = getTextRects(name);
		const lineTops = new Set(rects.map((rect) => Math.round(rect.top)));
		const textRight = Math.max(...rects.map((rect) => rect.right));
		expect(lineTops.size, 'lines').to.be.greaterThan(1);
		expect(textRight).to.be.at.most(Math.ceil(contentRight));
		expect(contentRight - textRight, 'space after the widest line, about one word').to.be.lessThan(100);
	});

	it('keeps a long property value to a single line', async () => {
		await render([makeItem('1', 'Short', 'Short'), makeItem('2', 'Long', 'A subtitle long enough to wrap '.repeat(6))]);

		const [short, long] = getCells('umb-document-table-column-property-value');
		expect(long.getBoundingClientRect().height).to.equal(short.getBoundingClientRect().height);
	});

	describe('truncated values', () => {
		const summaryAlias = 'Umb.Test.ValueSummary.LongText';
		const hiddenTextSummaryAlias = 'Umb.Test.ValueSummary.HiddenText';

		beforeEach(() => {
			renderedSummaries.clear();
			umbExtensionsRegistry.registerMany([
				{
					type: 'valueSummary',
					alias: summaryAlias,
					name: 'Test Long Text Value Summary',
					forValueType: TEST_VALUE_TYPE as keyof UmbValueTypeMap,
					element: UmbTestLongTextValueSummaryElement,
					api: UmbValueSummaryDefaultApi,
				},
				{
					type: 'valueSummary',
					alias: hiddenTextSummaryAlias,
					name: 'Test Hidden Text Value Summary',
					forValueType: TEST_HIDDEN_TEXT_VALUE_TYPE as keyof UmbValueTypeMap,
					element: UmbTestHiddenTextValueSummaryElement,
					api: UmbValueSummaryDefaultApi,
				},
			]);
		});

		afterEach(() => {
			umbExtensionsRegistry.unregisterMany([summaryAlias, hiddenTextSummaryAlias]);
		});

		function hover(columnElement: HTMLElement) {
			columnElement.dispatchEvent(new PointerEvent('pointerenter'));
		}

		it('shows the full text of a truncated value on hover', async () => {
			await render([makeItem('1', 'Long', LONG_SUBTITLE)]);

			const [value] = getCells('umb-document-table-column-property-value');
			hover(value);
			expect(value.title).to.equal(LONG_SUBTITLE);
		});

		it('shows the full text of a truncated value summary on hover, read through its shadow roots', async () => {
			await render([makeItem('1', 'Long', LONG_SUBTITLE, TEST_VALUE_TYPE)]);
			await waitUntil(() => renderedSummaries.size === 1, 'the value summary did not render');

			const [value] = getCells('umb-document-table-column-property-value');
			hover(value);
			expect(value.title).to.equal(`Summary: ${LONG_SUBTITLE}`);
		});

		it('leaves text that is not rendered out of the title', async () => {
			await render([makeItem('1', 'Long', LONG_SUBTITLE, TEST_HIDDEN_TEXT_VALUE_TYPE)]);
			await waitUntil(() => renderedSummaries.size === 1, 'the value summary did not render');

			const [value] = getCells('umb-document-table-column-property-value');
			hover(value);
			expect(value.title).to.equal(`Summary: ${LONG_SUBTITLE}`);
		});

		it('does not add a title to a value that fits', async () => {
			await render([makeItem('1', 'Short', 'Short')]);

			const [value] = getCells('umb-document-table-column-property-value');
			hover(value);
			expect(value.hasAttribute('title')).to.be.false;
		});
	});

	// Select all ticks every row through setSelection. A picker only copies a row when the
	// selection manager emits selected/deselected, which select and deselect do and setSelection does not.
	describe('bulk selection', () => {
		function table(): UmbTableElement {
			const found = element.shadowRoot?.querySelector('umb-table');
			expect(found, 'umb-table').to.exist;
			return found as UmbTableElement;
		}

		async function enableMultipleSelection() {
			host.collectionContext.selection.setSelectable(true);
			host.collectionContext.selection.setMultiple(true);
			table().dispatchEvent(new UmbTableSelectedEvent({ itemId: 'probe' }));
			await waitUntil(
				() => host.collectionContext.selection.isSelected('probe'),
				'the collection context did not take a selection',
			);
			host.collectionContext.selection.deselect('probe');
		}

		function listen() {
			const picked: Array<string | null> = [];
			const dropped: Array<string | null> = [];
			const onSelected = (event: Event) => {
				if (event instanceof UmbSelectedEvent) picked.push(event.unique);
			};
			const onDeselected = (event: Event) => {
				if (event instanceof UmbDeselectedEvent) dropped.push(event.unique);
			};
			host.addEventListener('selected', onSelected);
			host.addEventListener('deselected', onDeselected);
			return {
				picked,
				dropped,
				stop() {
					host.removeEventListener('selected', onSelected);
					host.removeEventListener('deselected', onDeselected);
				},
			};
		}

		it('emits a selected event for each row select all adds, without repeating rows already selected', async () => {
			await enableMultipleSelection();
			host.collectionContext.selection.select('1');

			const events = listen();
			try {
				const view = table();
				view.selection = ['1', '2', '3'];
				view.dispatchEvent(new UmbTableSelectedEvent());

				expect(host.collectionContext.selection.getSelection()).to.deep.equal(['1', '2', '3']);
				expect(events.picked).to.deep.equal(['2', '3']);
				expect(events.dropped).to.deep.equal([]);

				view.selection = ['1', '2', '3', '4'];
				view.dispatchEvent(new UmbTableSelectedEvent({ itemId: '4' }));

				expect(host.collectionContext.selection.getSelection()).to.deep.equal(['1', '2', '3', '4']);
				expect(events.picked).to.deep.equal(['2', '3', '4']);
			} finally {
				events.stop();
			}
		});

		it('emits a deselected event for each row deselect all removes', async () => {
			await enableMultipleSelection();
			host.collectionContext.selection.select('1');
			host.collectionContext.selection.select('2');

			const events = listen();
			try {
				const view = table();
				view.selection = [];
				view.dispatchEvent(new UmbTableDeselectedEvent());

				expect(host.collectionContext.selection.getSelection()).to.deep.equal([]);
				expect(events.dropped).to.deep.equal(['1', '2']);
				expect(events.picked).to.deep.equal([]);
			} finally {
				events.stop();
			}
		});
	});
});
