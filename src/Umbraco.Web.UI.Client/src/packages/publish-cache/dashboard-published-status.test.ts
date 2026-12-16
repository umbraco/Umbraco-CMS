import { UmbDashboardPublishedStatusElement } from './dashboard-published-status.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';

describe('UmbDashboardPublishedStatusElement', () => {
	let element: UmbDashboardPublishedStatusElement;

	beforeEach(async () => {
		element = await fixture(html`<umb-dashboard-published-status></umb-dashboard-published-status>`);
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbDashboardPublishedStatusElement);
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await expect(element).to.be.accessible(defaultA11yConfig);
		});
	}
});
