import { UmbPropertyEditorUIToggleElement } from './property-editor-ui-toggle.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { UmbPropertyEditorConfigCollection } from '@umbraco-cms/backoffice/property-editor';
import type { UmbInputToggleElement } from '@umbraco-cms/backoffice/components';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';

describe('UmbPropertyEditorUIToggleElement', () => {
	let element: UmbPropertyEditorUIToggleElement;

	beforeEach(async () => {
		element = await fixture(
			html`<umb-property-editor-ui-toggle
				name="Featured"
				.config=${new UmbPropertyEditorConfigCollection([])}></umb-property-editor-ui-toggle>`,
		);
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbPropertyEditorUIToggleElement);
	});

	it('renders non-string labels as their string form', async () => {
		element.config = new UmbPropertyEditorConfigCollection([
			{ alias: 'showLabels', value: true },
			{ alias: 'labelOn', value: 1 },
			{ alias: 'labelOff', value: 0 },
			{ alias: 'ariaLabel', value: 42 },
		]);
		await element.updateComplete;

		const toggle = element.shadowRoot?.querySelector<UmbInputToggleElement>('umb-input-toggle');
		expect(toggle?.labelOn).to.equal('1');
		expect(toggle?.labelOff).to.equal('0');
		expect(toggle?.ariaLabel).to.equal('42');
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await expect(element).shadowDom.to.be.accessible(defaultA11yConfig);
		});
	}
});
