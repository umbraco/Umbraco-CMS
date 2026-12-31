import type { UmbLogViewerMessageTemplatesOverviewElement } from './log-viewer-message-templates-overview.element.js';
import { expectLastCharacterAfterTheRest } from '../../../../log-viewer-text-direction.test-utils.js';
import { aTimeout, fixture, html } from '@open-wc/testing-helpers';
import { UmbObjectState } from '@umbraco-cms/backoffice/observable-api';

import '../../../../../../libs/context-api/provide/context-provider.element.js';
import './log-viewer-message-templates-overview.element.js';

const messageTemplate = 'Document {Name} has been published.';

const context = {
	messageTemplates: new UmbObjectState({ items: [{ messageTemplate, count: 3 }], total: 1 }).asObservable(),
	getMessageTemplates: () => undefined,
	getHostElement: () => document.body,
};

describe('UmbLogViewerMessageTemplatesOverviewElement', () => {
	for (const dir of ['ltr', 'rtl']) {
		it(`keeps message templates in their own direction in ${dir}`, async () => {
			const container = await fixture<HTMLDivElement>(html`
				<div dir=${dir} style="width: 600px">
					<umb-context-provider key="UmbLogViewerWorkspaceContext" .value=${context}>
						<umb-log-viewer-message-templates-overview></umb-log-viewer-message-templates-overview>
					</umb-context-provider>
				</div>
			`);
			const element = container.querySelector<UmbLogViewerMessageTemplatesOverviewElement>(
				'umb-log-viewer-message-templates-overview',
			)!;
			await aTimeout(0);
			await element.updateComplete;

			expectLastCharacterAfterTheRest(element.shadowRoot!, messageTemplate);
		});
	}
});
