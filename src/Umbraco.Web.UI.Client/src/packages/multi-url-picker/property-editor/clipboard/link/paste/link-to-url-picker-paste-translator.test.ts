import { UmbLinkToUrlPickerClipboardPastePropertyValueTranslator } from './link-to-url-picker-paste-translator.js';
import type { UmbLinkClipboardEntryItemModel } from '../../../../clipboard/types.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import type { UmbPropertyEditorConfig } from '@umbraco-cms/backoffice/property-editor';

@customElement('test-link-to-url-picker-paste-host')
class UmbTestControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

const link: UmbLinkClipboardEntryItemModel = {
	type: 'document',
	unique: 'document-1',
	name: 'Home',
	url: '/',
	queryString: '#top',
	target: '_blank',
	culture: 'en-US',
	icon: 'icon-home',
};

describe('UmbLinkToUrlPickerClipboardPastePropertyValueTranslator', () => {
	let pasteTranslator: UmbLinkToUrlPickerClipboardPastePropertyValueTranslator;

	beforeEach(() => {
		const hostElement = new UmbTestControllerHostElement();
		document.body.innerHTML = '';
		document.body.appendChild(hostElement);
		pasteTranslator = new UmbLinkToUrlPickerClipboardPastePropertyValueTranslator(hostElement);
	});

	// The config comes from UmbPropertyContext.getConfig(), which returns the raw array of config properties —
	// not an UmbPropertyEditorConfigCollection.
	it('pastes each link as it was copied when the configuration allows all of it', async () => {
		const config: UmbPropertyEditorConfig = [{ alias: 'allowCultureSpecificDocumentLinks', value: true }];

		expect(await pasteTranslator.translate([link], config)).to.deep.equal([link]);
	});

	it('leaves out the anchor or query string when the URL picker hides it', async () => {
		const config: UmbPropertyEditorConfig = [
			{ alias: 'hideAnchor', value: true },
			{ alias: 'allowCultureSpecificDocumentLinks', value: true },
		];

		const [result] = await pasteTranslator.translate([link], config);

		expect(result.queryString).to.be.null;
		expect(result.culture).to.equal('en-US');
	});

	it('leaves out the culture when the URL picker does not allow culture-specific links', async () => {
		const [result] = await pasteTranslator.translate([link], []);

		expect(result.culture).to.be.null;
		expect(result.queryString).to.equal('#top');
	});

	it('throws when the value is missing', async () => {
		let error: unknown;
		try {
			await pasteTranslator.translate(undefined as never, undefined);
		} catch (e) {
			error = e;
		}
		expect(error).to.be.instanceOf(Error);
	});
});
