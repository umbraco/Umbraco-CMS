import { UmbDictionaryTableCollectionViewElement } from './dictionary-table-collection-view.element.js';
import { expect, fixture, html } from '@open-wc/testing';

describe('UmbDictionaryTableCollectionViewElement', () => {
	let element: UmbDictionaryTableCollectionViewElement;

	beforeEach(async () => {
		element = await fixture(html`<umb-dictionary-table-collection-view></umb-dictionary-table-collection-view>`);
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbDictionaryTableCollectionViewElement);
	});

	it('scrolls horizontally when the table is wider than the available space', async () => {
		const container = await fixture<HTMLDivElement>(html`<div style="width: 200px"></div>`);
		container.appendChild(element);
		const wide = document.createElement('div');
		wide.style.width = '2000px';
		wide.style.height = '1px';
		element.shadowRoot!.appendChild(wide);

		expect(getComputedStyle(element).overflowX).to.equal('auto');
		expect(element.clientWidth).to.equal(200);
		expect(element.scrollWidth).to.be.greaterThan(element.clientWidth);
	});
});
