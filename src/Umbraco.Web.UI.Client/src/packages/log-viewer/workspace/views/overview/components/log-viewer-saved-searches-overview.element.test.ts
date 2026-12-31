import type { UmbLogViewerSavedSearchesOverviewElement } from './log-viewer-saved-searches-overview.element.js';
import { expectLastCharacterAfterTheRest } from '../../../../log-viewer-text-direction.test-utils.js';
import { expect } from 'vitest';
import { aTimeout, fixture, html } from '@open-wc/testing-helpers';
import { UmbObjectState } from '@umbraco-cms/backoffice/observable-api';

import '../../../../../../libs/context-api/provide/context-provider.element.js';
import './log-viewer-saved-searches-overview.element.js';

const name = "Find all logs that have the property 'Duration'";

const context = {
	savedSearches: new UmbObjectState({ items: [{ name, query: 'Has(Duration)' }], total: 1 }).asObservable(),
	getSavedSearches: () => undefined,
	getHostElement: () => document.body,
};

async function renderSavedSearches(dir: string, width: number) {
	const container = await fixture<HTMLDivElement>(html`
		<div dir=${dir} style="width: ${width}px">
			<umb-context-provider key="UmbLogViewerWorkspaceContext" .value=${context}>
				<umb-log-viewer-saved-searches-overview></umb-log-viewer-saved-searches-overview>
			</umb-context-provider>
		</div>
	`);
	const element = container.querySelector<UmbLogViewerSavedSearchesOverviewElement>(
		'umb-log-viewer-saved-searches-overview',
	)!;
	await aTimeout(0);
	await element.updateComplete;
	await Promise.all([...element.shadowRoot!.querySelectorAll('uui-menu-item')].map((item) => item.updateComplete));
	return element.shadowRoot!;
}

describe('UmbLogViewerSavedSearchesOverviewElement', () => {
	for (const dir of ['ltr', 'rtl']) {
		it(`keeps saved search names in their own direction in ${dir}`, async () => {
			const root = await renderSavedSearches(dir, 600);
			expectLastCharacterAfterTheRest(root, name);
		});
	}

	it('truncates a long saved search name with an ellipsis', async () => {
		const root = await renderSavedSearches('ltr', 200);
		const label = [...root.querySelectorAll('bdi')].find((bdi) => bdi.textContent === name)!;
		expect(label.scrollWidth).to.be.greaterThan(label.clientWidth);
		expect(getComputedStyle(label).textOverflow).to.equal('ellipsis');
	});
});
