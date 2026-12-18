import { UmbPropertyEditorUINumberElement } from './property-editor-ui-number.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { UmbPropertyEditorConfigCollection } from '@umbraco-cms/backoffice/property-editor';
import type { UUIInputElement } from '@umbraco-cms/backoffice/external/uui';

describe('UmbPropertyEditorUINumberElement', () => {
	it('is defined with its own instance', async () => {
		const element = await fixture(html`<umb-property-editor-ui-number></umb-property-editor-ui-number>`);
		expect(element).to.be.instanceOf(UmbPropertyEditorUINumberElement);
	});

	it('renders a non-string placeholder as its string form', async () => {
		const element = await fixture<UmbPropertyEditorUINumberElement>(
			html`<umb-property-editor-ui-number
				.config=${new UmbPropertyEditorConfigCollection([
					{ alias: 'placeholder', value: 12 },
				])}></umb-property-editor-ui-number>`,
		);

		const input = element.shadowRoot?.querySelector<UUIInputElement>('uui-input');
		expect(input?.placeholder).to.equal('12');
	});
});
