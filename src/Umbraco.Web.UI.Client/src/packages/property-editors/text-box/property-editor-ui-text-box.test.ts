import { UmbPropertyEditorUITextBoxElement } from './property-editor-ui-text-box.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { UmbPropertyEditorConfigCollection } from '@umbraco-cms/backoffice/property-editor';
import type { UUIInputElement } from '@umbraco-cms/backoffice/external/uui';

describe('UmbPropertyEditorUITextBoxElement', () => {
	it('is defined with its own instance', async () => {
		const element = await fixture(html`<umb-property-editor-ui-text-box></umb-property-editor-ui-text-box>`);
		expect(element).to.be.instanceOf(UmbPropertyEditorUITextBoxElement);
	});

	it('renders a non-string placeholder as its string form', async () => {
		const element = await fixture<UmbPropertyEditorUITextBoxElement>(
			html`<umb-property-editor-ui-text-box
				.config=${new UmbPropertyEditorConfigCollection([
					{ alias: 'placeholder', value: 12 },
				])}></umb-property-editor-ui-text-box>`,
		);

		const input = element.shadowRoot?.querySelector<UUIInputElement>('uui-input');
		expect(input?.placeholder).to.equal('12');
	});
});
