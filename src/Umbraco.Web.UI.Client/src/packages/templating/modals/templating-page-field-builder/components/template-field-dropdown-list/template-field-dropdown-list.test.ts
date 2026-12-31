import { UmbTemplateFieldDropdownListElement } from './template-field-dropdown-list.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';
describe('UmbInputDateElement', () => {
	let element: UmbTemplateFieldDropdownListElement;

	beforeEach(async () => {
		element = await fixture(html` <umb-template-field-dropdown-list></umb-template-field-dropdown-list> `);
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbTemplateFieldDropdownListElement);
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await expect(element).shadowDom.to.be.accessible(defaultA11yConfig);
		});
	}
});
