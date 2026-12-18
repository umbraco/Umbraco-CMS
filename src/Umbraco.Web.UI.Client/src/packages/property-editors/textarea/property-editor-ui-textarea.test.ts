import { UmbPropertyEditorUITextareaElement } from './property-editor-ui-textarea.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { UmbPropertyEditorConfigCollection } from '@umbraco-cms/backoffice/property-editor';
import type { UUITextareaElement } from '@umbraco-cms/backoffice/external/uui';

describe('UmbPropertyEditorUITextareaElement', () => {
	it('is defined with its own instance', async () => {
		const element = await fixture(html`<umb-property-editor-ui-textarea></umb-property-editor-ui-textarea>`);
		expect(element).to.be.instanceOf(UmbPropertyEditorUITextareaElement);
	});

	it('renders a non-string placeholder as its string form', async () => {
		const element = await fixture<UmbPropertyEditorUITextareaElement>(
			html`<umb-property-editor-ui-textarea
				.config=${new UmbPropertyEditorConfigCollection([
					{ alias: 'placeholder', value: 12 },
				])}></umb-property-editor-ui-textarea>`,
		);

		const textarea = element.shadowRoot?.querySelector<UUITextareaElement>('uui-textarea');
		expect(textarea?.placeholder).to.equal('12');
	});
});
