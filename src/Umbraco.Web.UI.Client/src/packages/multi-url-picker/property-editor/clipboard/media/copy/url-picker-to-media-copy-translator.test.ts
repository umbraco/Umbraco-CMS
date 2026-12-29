import { UmbUrlPickerToMediaClipboardCopyPropertyValueTranslator } from './url-picker-to-media-copy-translator.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';

@customElement('test-url-picker-to-media-copy-host')
class UmbTestControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbUrlPickerToMediaClipboardCopyPropertyValueTranslator', () => {
	let copyTranslator: UmbUrlPickerToMediaClipboardCopyPropertyValueTranslator;

	beforeEach(() => {
		const hostElement = new UmbTestControllerHostElement();
		document.body.innerHTML = '';
		document.body.appendChild(hostElement);
		copyTranslator = new UmbUrlPickerToMediaClipboardCopyPropertyValueTranslator(hostElement);
	});

	it('maps the media links to bare media references and leaves out the other links', async () => {
		const result = await copyTranslator.translate([
			{ type: 'media', unique: 'media-1', name: 'Logo' },
			{ type: 'document', unique: 'document-1', name: 'Home' },
			{ type: 'external', url: 'https://umbraco.com' },
			{ type: 'media', unique: 'media-2', name: 'Banner' },
		]);

		expect(result).to.deep.equal([{ unique: 'media-1' }, { unique: 'media-2' }]);
	});

	it('has no value when there are no media links', async () => {
		const result = await copyTranslator.translate([{ type: 'external', url: 'https://umbraco.com' }]);

		expect(result).to.be.undefined;
	});

	it('throws when the property value is missing', async () => {
		let error: unknown;
		try {
			await copyTranslator.translate(undefined as never);
		} catch (e) {
			error = e;
		}
		expect(error).to.be.instanceOf(Error);
	});
});
