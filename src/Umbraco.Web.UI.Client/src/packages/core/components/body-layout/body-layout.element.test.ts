import { UmbBodyLayoutElement } from './body-layout.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';

describe('UmbBodyLayoutElement', () => {
	it('scrolls the main content area to the top', async () => {
		const element = await fixture<UmbBodyLayoutElement>(
			html`<umb-body-layout style="height: 100px"><div style="height: 1000px"></div></umb-body-layout>`,
		);

		// Scroll view down:
		const scrollContainer = element.shadowRoot!.querySelector('#main') as HTMLElement;
		scrollContainer.scrollTop = 400;
		expect(scrollContainer.scrollTop).to.be.greaterThan(0);

		// Ask umb-body-layout to scroll to the top:
		element.getScrollContainer()?.scrollTo({ top: 0, behavior: 'instant' });

		expect(scrollContainer.scrollTop).to.equal(0);
	});

	for (const dir of ['ltr', 'rtl']) {
		it(`places the navigation at the inline end in ${dir}`, async () => {
			const container = await fixture<HTMLDivElement>(html`
				<div dir=${dir} style="width: 800px">
					<umb-body-layout headline="Headline">
						<span slot="navigation">Navigation</span>
					</umb-body-layout>
				</div>
			`);
			const element = container.querySelector('umb-body-layout')!;
			await element.updateComplete;
			const layout = element.getBoundingClientRect();
			const navigation = container.querySelector('span')!.getBoundingClientRect();

			const gapToInlineEnd = dir === 'ltr' ? layout.right - navigation.right : navigation.left - layout.left;
			const gapToInlineStart = dir === 'ltr' ? navigation.left - layout.left : layout.right - navigation.right;
			expect(gapToInlineEnd).to.be.lessThan(gapToInlineStart);
		});
	}
});
