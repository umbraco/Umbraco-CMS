import { UmbUrlPickerToLinkClipboardCopyPropertyValueTranslator } from './url-picker-to-link-copy-translator.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';

@customElement('test-url-picker-to-link-copy-host')
class UmbTestControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbUrlPickerToLinkClipboardCopyPropertyValueTranslator', () => {
	let copyTranslator: UmbUrlPickerToLinkClipboardCopyPropertyValueTranslator;

	beforeEach(() => {
		const hostElement = new UmbTestControllerHostElement();
		document.body.innerHTML = '';
		document.body.appendChild(hostElement);
		copyTranslator = new UmbUrlPickerToLinkClipboardCopyPropertyValueTranslator(hostElement);
	});

	it('keeps what makes up each link and leaves out the state of its target', async () => {
		const result = await copyTranslator.translate([
			{
				type: 'document',
				unique: 'document-1',
				name: 'Home',
				url: '/',
				queryString: '#top',
				target: '_blank',
				culture: 'en-US',
				icon: 'icon-home',
				published: true,
				trashed: false,
			},
			{ type: 'external', name: 'Umbraco', url: 'https://umbraco.com' },
		]);

		expect(result).to.deep.equal([
			{
				type: 'document',
				unique: 'document-1',
				name: 'Home',
				url: '/',
				queryString: '#top',
				target: '_blank',
				culture: 'en-US',
				icon: 'icon-home',
			},
			{
				type: 'external',
				unique: null,
				name: 'Umbraco',
				url: 'https://umbraco.com',
				queryString: null,
				target: null,
				culture: null,
				icon: null,
			},
		]);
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
