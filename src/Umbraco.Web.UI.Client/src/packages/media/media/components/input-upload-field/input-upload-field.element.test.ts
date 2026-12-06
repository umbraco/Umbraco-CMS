import type { UmbInputUploadFieldElement } from './input-upload-field.element.js';
import './input-upload-field.element.js';
import { expect } from '@open-wc/testing';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbTemporaryFileStore } from '@umbraco-cms/backoffice/temporary-file';

@customElement('umb-test-input-upload-field-host')
class UmbTestInputUploadFieldHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	readonly store = new UmbTemporaryFileStore(this);
}

describe('UmbInputUploadFieldElement', () => {
	let host: UmbTestInputUploadFieldHostElement;

	beforeEach(() => {
		host = new UmbTestInputUploadFieldHostElement();
		document.body.appendChild(host);
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	async function render(temporaryFileId: string) {
		const element = document.createElement('umb-input-upload-field') as UmbInputUploadFieldElement;
		// The preview URL of the earlier instance was revoked when that instance was removed.
		element.value = { src: 'blob:https://localhost/revoked', temporaryFileId };
		host.appendChild(element);
		await element.updateComplete;
		return element;
	}

	it('shows a pending upload made by an earlier instance of the element', async () => {
		const file = new File(['document'], 'document.pdf', { type: 'application/pdf' });
		host.store.append({ temporaryUnique: 'temporary-file-1', file });

		const element = await render('temporary-file-1');

		expect(element.temporaryFile?.file).to.equal(file);
		expect(element.value?.src).to.match(/^blob:/);
		expect(element.value?.src).to.not.equal('blob:https://localhost/revoked');
	});

	it('keeps the temporary file of a pending upload made by an earlier instance of the element', async () => {
		host.store.append({ temporaryUnique: 'temporary-file-1', file: new File(['document'], 'document.pdf') });

		const element = await render('temporary-file-1');

		expect(element.value?.temporaryFileId).to.equal('temporary-file-1');
	});
});
