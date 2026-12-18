import './value-summary.element.js';
import { UmbValueSummaryExtensionElement } from './value-summary.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';

describe('UmbValueSummaryExtensionElement', () => {
	let element: UmbValueSummaryExtensionElement;

	afterEach(() => {
		// fixture handles its own cleanup
	});

	it('should be defined', async () => {
		element = await fixture(html`<umb-value-summary-extension></umb-value-summary-extension>`);
		expect(element).to.be.instanceOf(UmbValueSummaryExtensionElement);
	});

	it('should accept valueType and value properties', async () => {
		element = await fixture(html`<umb-value-summary-extension .valueType=${'test'} .value=${'hello'}></umb-value-summary-extension>`);
		expect(element.valueType).to.equal('test');
		expect(element.value).to.equal('hello');
	});

	it('should render nothing without valueType', async () => {
		element = await fixture(html`<umb-value-summary-extension .value=${'hello'}></umb-value-summary-extension>`);
		expect(element.shadowRoot!.innerHTML).to.not.contain('umb-extension-with-api-slot');
	});

	it('should render extension-with-api-slot when valueType is set', async () => {
		element = await fixture(
			html`<umb-value-summary-extension .valueType=${'Umb.Test.Slot'} .value=${'hello'}></umb-value-summary-extension>`,
		);
		const slot = element.shadowRoot!.querySelector('umb-extension-with-api-slot');
		expect(slot).to.not.be.null;
		expect(slot!.getAttribute('type')).to.equal('valueSummary');
	});
});
