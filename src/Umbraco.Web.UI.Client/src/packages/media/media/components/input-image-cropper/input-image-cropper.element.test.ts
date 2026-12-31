import type { UmbInputImageCropperElement } from './input-image-cropper.element.js';
import type { UmbInputImageCropperFieldElement } from './image-cropper-field.element.js';
import './input-image-cropper.element.js';
import { expect } from 'vitest';
import { waitUntil } from '@open-wc/testing-helpers';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbTemporaryFileConfigStore, UmbTemporaryFileStore } from '@umbraco-cms/backoffice/temporary-file';

@customElement('umb-test-input-image-cropper-host')
class UmbTestInputImageCropperHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	readonly store = new UmbTemporaryFileStore(this);

	constructor() {
		super();
		new UmbTemporaryFileConfigStore(this);
	}
}

describe('UmbInputImageCropperElement', () => {
	let host: UmbTestInputImageCropperHostElement;

	beforeEach(() => {
		host = new UmbTestInputImageCropperHostElement();
		document.body.appendChild(host);
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	async function render(temporaryFileId: string) {
		const element = document.createElement('umb-input-image-cropper') as UmbInputImageCropperElement;
		element.value = { temporaryFileId, src: '', crops: [], focalPoint: null };
		host.appendChild(element);
		await waitUntil(
			() => element.shadowRoot?.querySelector('umb-image-cropper-field, umb-input-dropzone'),
			'The element did not finish loading.',
		);
		await element.updateComplete;
		return element;
	}

	it('shows a pending upload made by an earlier instance of the element', async () => {
		const file = new File(['image'], 'image.png', { type: 'image/png' });
		host.store.append({ temporaryUnique: 'temporary-file-1', file });

		const element = await render('temporary-file-1');

		const field = element.shadowRoot!.querySelector<UmbInputImageCropperFieldElement>('umb-image-cropper-field');
		expect(field).to.exist;
		expect(field!.file).to.equal(file);
	});

	it('shows the upload area for a pending upload whose file is not available', async () => {
		const element = await render('unknown-temporary-file');

		expect(element.shadowRoot!.querySelector('umb-image-cropper-field')).to.not.exist;
		expect(element.shadowRoot!.querySelector('umb-input-dropzone')).to.exist;
	});
});
