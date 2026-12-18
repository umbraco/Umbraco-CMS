import { UmbUserGroupInputElement } from './user-group-input.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';

describe('UmbUserGroupInputElement', () => {
	let element: UmbUserGroupInputElement;

	beforeEach(async () => {
		element = await fixture(html`<umb-user-group-input></umb-user-group-input>`);
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbUserGroupInputElement);
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await expect(element).shadowDom.to.be.accessible(defaultA11yConfig);
		});
	}
});
