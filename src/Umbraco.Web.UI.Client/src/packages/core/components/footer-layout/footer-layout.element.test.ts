import { UmbFooterLayoutElement } from './footer-layout.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';

describe('UmbFooterLayoutElement', () => {
	it('is defined with its own instance', async () => {
		const element = await fixture(html`<umb-footer-layout></umb-footer-layout>`);
		expect(element).to.be.instanceOf(UmbFooterLayoutElement);
	});

	for (const dir of ['ltr', 'rtl']) {
		it(`places the actions at the inline end in ${dir}`, async () => {
			const container = await fixture<HTMLDivElement>(html`
				<div dir=${dir} style="width: 800px">
					<umb-footer-layout>
						<span>Breadcrumb</span>
						<button slot="actions">Save</button>
					</umb-footer-layout>
				</div>
			`);
			const layout = container.querySelector('umb-footer-layout')!.getBoundingClientRect();
			const actions = container.querySelector('button')!.getBoundingClientRect();

			const gapToInlineEnd = dir === 'ltr' ? layout.right - actions.right : actions.left - layout.left;
			const gapToInlineStart = dir === 'ltr' ? actions.left - layout.left : layout.right - actions.right;
			expect(gapToInlineEnd).to.be.lessThan(gapToInlineStart);
		});
	}
});
