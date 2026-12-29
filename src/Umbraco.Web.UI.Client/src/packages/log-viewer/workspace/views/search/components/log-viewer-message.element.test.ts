import { UmbLogViewerMessageElement } from './log-viewer-message.element.js';
import {
	expectColonAfterName,
	expectFirstCharacterBeforeTheRest,
} from '../../../../log-viewer-text-direction.test-utils.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';

describe('UmbLogViewerMessageElement', () => {
	it('is defined with its own instance', () => {
		expect(document.createElement('umb-log-viewer-message')).to.be.instanceOf(UmbLogViewerMessageElement);
	});

	for (const dir of ['ltr', 'rtl']) {
		it(`keeps log messages, property names and values in their own direction in ${dir}`, async () => {
			const container = await fixture<HTMLDivElement>(html`
				<div dir=${dir} style="width: 1000px">
					<umb-log-viewer-message
						open
						.renderedMessage=${'"Home" was published'}
						.properties=${[{ name: '@RequestPath', value: '/umbraco/api' }]}></umb-log-viewer-message>
				</div>
			`);
			const element = container.querySelector<UmbLogViewerMessageElement>('umb-log-viewer-message')!;
			await element.updateComplete;
			const root = element.shadowRoot!;

			expectFirstCharacterBeforeTheRest(root, '"Home" was published');
			expectFirstCharacterBeforeTheRest(root, '@MessageTemplate');
			expectFirstCharacterBeforeTheRest(root, '@RequestPath');
			expectFirstCharacterBeforeTheRest(root, '/umbraco/api');
			const nameCell = [...root.querySelectorAll('.property-name')].find((cell) =>
				cell.textContent?.includes('@RequestPath'),
			)!;
			expectColonAfterName(nameCell, '@RequestPath');
		});
	}
});
