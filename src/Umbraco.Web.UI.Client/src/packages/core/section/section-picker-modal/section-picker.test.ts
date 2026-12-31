import { UmbSectionPickerModalElement } from './section-picker-modal.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';

describe('UmbSectionPickerModalElement', () => {
	let element: UmbSectionPickerModalElement;

	beforeEach(async () => {
		element = await fixture(html`<umb-section-picker-modal></umb-section-picker-modal>`);
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbSectionPickerModalElement);
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await expect(element).shadowDom.to.be.accessible(defaultA11yConfig);
		});
	}
});
