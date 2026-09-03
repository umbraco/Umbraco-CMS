import { UmbUfmLocalizeElement } from './localize.element.js';
import { aTimeout, elementUpdated, expect, fixture, html } from '@open-wc/testing';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { umbLocalizationRegistry } from '@umbraco-cms/backoffice/localization';
import type { ManifestLocalization } from '@umbraco-cms/backoffice/localization';

const english: ManifestLocalization = {
	type: 'localization',
	alias: 'test.ufm-localize.en',
	name: 'Test English (ufm-localize)',
	weight: 100,
	meta: {
		culture: 'en',
		localizations: {
			ufmLocalizeTest: {
				// The #23427 need: markup inside a resolved term.
				markup: 'Read <a href="https://umbraco.com">the docs</a> for more info.',
				plain: 'Just a plain sentence.',
				nestedComponent: 'See {#ufmLocalizeTest_markup} for more.',
			},
		},
	},
};

async function renderLocalize(alias: string): Promise<UmbUfmLocalizeElement> {
	const element: UmbUfmLocalizeElement = await fixture(html`<ufm-localize alias=${alias}></ufm-localize>`);
	await elementUpdated(element);
	return element;
}

describe('ufm-localize', () => {
	before(async () => {
		umbExtensionsRegistry.registerMany([english]);
		umbLocalizationRegistry.loadLanguage(english.meta.culture);

		// `<ufm-localize>` resolves its term synchronously in the `alias` property setter, which fires
		// before `connectedCallback` — earlier than `loadLanguage()`'s async subscription can populate
		// the term set. Waiting for the load to settle here, once, keeps every test's fixture creation
		// past that window, since `alias` is set as part of `fixture()` itself.
		let attempts = 0;
		while (!umbLocalizationRegistry.localizations.has(english.meta.culture) && attempts++ < 50) {
			await aTimeout(10);
		}
	});

	it('renders markup in a resolved term — the #23427 need', async () => {
		const element = await renderLocalize('ufmLocalizeTest_markup');

		const link = element.shadowRoot?.querySelector('a');
		expect(link).to.exist;
		expect(link?.getAttribute('href')).to.equal('https://umbraco.com');
		expect(link?.textContent).to.equal('the docs');
	});

	it('renders a term without markup unchanged', async () => {
		const element = await renderLocalize('ufmLocalizeTest_plain');

		expect(element.shadowRoot?.textContent?.trim()).to.equal('Just a plain sentence.');
	});

	it('renders the alias itself when the key is missing', async () => {
		const element = await renderLocalize('ufmLocalizeTest_missing');

		expect(element.shadowRoot?.textContent?.trim()).to.equal('ufmLocalizeTest_missing');
	});

	it('leaves a UFM component token inside a resolved term literal', async () => {
		const element = await renderLocalize('ufmLocalizeTest_nestedComponent');

		expect(element.shadowRoot?.querySelector('ufm-localize')).to.be.null;
		expect(element.shadowRoot?.textContent).to.include('{#ufmLocalizeTest_markup}');
	});
});
