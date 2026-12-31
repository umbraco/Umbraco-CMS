import { UmbSettingsWelcomeDashboardElement } from './settings-welcome-dashboard.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';

describe('UmbSettingsWelcomeDashboardElement', () => {
	let element: UmbSettingsWelcomeDashboardElement;

	beforeEach(async () => {
		element = await fixture(html`<umb-settings-welcome-dashboard></umb-settings-welcome-dashboard>`);
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbSettingsWelcomeDashboardElement);
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await expect(element).to.be.accessible(defaultA11yConfig);
		});
	}
});
