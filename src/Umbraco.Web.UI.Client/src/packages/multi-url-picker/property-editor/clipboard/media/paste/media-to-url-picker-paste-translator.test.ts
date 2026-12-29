import { UmbMediaToUrlPickerClipboardPastePropertyValueTranslator } from './media-to-url-picker-paste-translator.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';
import { UmbMediaItemStore } from '../../../../../media/media/repository/item/media-item.store.js';
import { UmbMediaUrlStore } from '../../../../../media/media/url/repository/media-url.store.js';

const PLACEHOLDER_73640_ID = '76c02ec8-6a82-4c47-95da-56f6628b58fb';

@customElement('test-media-to-url-picker-paste-host')
class UmbTestControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbMediaItemStore(this);
		new UmbMediaUrlStore(this);
	}
}

describe('UmbMediaToUrlPickerClipboardPastePropertyValueTranslator', () => {
	let pasteTranslator: UmbMediaToUrlPickerClipboardPastePropertyValueTranslator;

	before(async () => {
		await useMockSet('kitchenSink');
	});

	beforeEach(() => {
		const hostElement = new UmbTestControllerHostElement();
		document.body.innerHTML = '';
		document.body.appendChild(hostElement);
		pasteTranslator = new UmbMediaToUrlPickerClipboardPastePropertyValueTranslator(hostElement);
	});

	it('maps each media reference to a media link with the name, icon and URL of the media', async () => {
		const [link] = await pasteTranslator.translate([{ unique: PLACEHOLDER_73640_ID }]);

		expect(link.type).to.equal('media');
		expect(link.unique).to.equal(PLACEHOLDER_73640_ID);
		expect(link.name).to.equal('Placeholder 73640');
		expect(link.icon).to.equal('icon-picture');
		expect(link.url).to.equal('/umbraco/backoffice/assets/umb-pattern-pink.png');
	});

	it('pastes nothing for an empty value', async () => {
		expect(await pasteTranslator.translate([])).to.deep.equal([]);
	});

	it('throws when the value is missing', async () => {
		let error: unknown;
		try {
			await pasteTranslator.translate(undefined as never);
		} catch (e) {
			error = e;
		}
		expect(error).to.be.instanceOf(Error);
	});
});
