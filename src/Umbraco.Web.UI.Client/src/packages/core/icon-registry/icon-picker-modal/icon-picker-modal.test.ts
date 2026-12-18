import { UmbIconPickerModalElement } from './icon-picker-modal.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';

describe('UmbIconPickerModalElement', () => {
	let element: UmbIconPickerModalElement;

	beforeEach(async () => {
		element = await fixture(html`<umb-icon-picker-modal></umb-icon-picker-modal>`);
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbIconPickerModalElement);
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		// TODO: reinstate once uui-color-swatch stops nesting its button inside role="radio" (axe: nested-interactive).
		it.skip('passes the a11y audit', async () => {
			await expect(element).shadowDom.to.be.accessible(defaultA11yConfig);
		});
	}
});
