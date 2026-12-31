import { UmbImageCropperPreviewElement } from './image-cropper-preview.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';

function getTextLeft(root: Node, text: string) {
	const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
	while (walker.nextNode()) {
		const node = walker.currentNode as Text;
		const index = node.data.indexOf(text);
		if (index === -1) continue;
		const range = document.createRange();
		range.setStart(node, index);
		range.setEnd(node, index + text.length);
		return range.getBoundingClientRect().left;
	}
	throw new Error(`Text "${text}" not found`);
}

describe('UmbImageCropperPreviewElement', () => {
	it('is defined with its own instance', async () => {
		const element = await fixture(html`<umb-image-cropper-preview></umb-image-cropper-preview>`);
		expect(element).to.be.instanceOf(UmbImageCropperPreviewElement);
	});

	it('shows the crop dimensions as width x height in a right-to-left layout', async () => {
		const container = await fixture(
			html`<div dir="rtl">
				<umb-image-cropper-preview .crop=${{ alias: 'banner', width: 1200, height: 400 }}></umb-image-cropper-preview>
			</div>`,
		);
		const element = container.querySelector<UmbImageCropperPreviewElement>('umb-image-cropper-preview')!;
		await element.updateComplete;

		const dimensions = element.shadowRoot!.querySelector('#dimensions')!;
		const widthLeft = getTextLeft(dimensions, '1200');
		const separatorLeft = getTextLeft(dimensions, 'x');
		const heightLeft = getTextLeft(dimensions, '400');

		expect(widthLeft).to.be.lessThan(separatorLeft);
		expect(separatorLeft).to.be.lessThan(heightLeft);
	});
});
