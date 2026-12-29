import { UmbDashboardTelemetryElement } from './dashboard-telemetry.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';

describe('UmbDashboardTelemetryElement', () => {
	let element: UmbDashboardTelemetryElement;

	beforeEach(async () => {
		element = await fixture(html`<umb-dashboard-telemetry></umb-dashboard-telemetry>`);
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbDashboardTelemetryElement);
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await expect(element).to.be.accessible(defaultA11yConfig);
		});
	}
});
