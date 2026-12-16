import { UmbUfmLocalizeElement } from './localize.element.js';
import { expect } from 'vitest';
import { elementUpdated, fixture, html, waitUntil } from '@open-wc/testing-helpers';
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
				markup: 'Read <a href="https://umbraco.com">the docs</a> for more info.',
				plain: 'Just a plain sentence.',
				nestedComponent: 'See {#ufmLocalizeTest_markup} for more.',
				nestedElements:
					'See <ufm-localize alias="ufmLocalizeTest_plain"></ufm-localize> and <umb-ufm-render markdown="{#ufmLocalizeTest_plain}"></umb-ufm-render> for more.',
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
	beforeAll(async () => {
		umbExtensionsRegistry.registerMany([english]);
		umbLocalizationRegistry.loadLanguage(english.meta.culture);
	});

	it('renders filtered output as text, not markup', async () => {
		const element: UmbUfmLocalizeElement = await fixture(
			html`<ufm-localize alias="ufmLocalizeTest_markup" filters="truncate:200"></ufm-localize>`,
		);
		await waitUntil(
			() => element.shadowRoot?.textContent?.includes('<a href'),
			'the filtered term was never rendered as text',
		);

		expect(element.shadowRoot?.innerHTML.includes('<a href=')).to.be.false;
	});

	it('renders markup contained in a resolved term', async () => {
		const element = await renderLocalize('ufmLocalizeTest_markup');

		await waitUntil(() => element.shadowRoot?.querySelector('a'), 'the term was never resolved');
		const link = element.shadowRoot?.querySelector('a');
		expect(link).to.exist;
		expect(link?.getAttribute('href')).to.equal('https://umbraco.com');
		expect(link?.textContent).to.equal('the docs');
	});

	it('renders a term without markup unchanged', async () => {
		const element = await renderLocalize('ufmLocalizeTest_plain');
		await waitUntil(
			() => element.shadowRoot?.textContent?.trim() !== 'ufmLocalizeTest_plain',
			'the term was never resolved',
		);

		expect(element.shadowRoot?.textContent?.trim()).to.equal('Just a plain sentence.');
	});

	it('renders the alias itself when the key is missing', async () => {
		const element = await renderLocalize('ufmLocalizeTest_missing');

		expect(element.shadowRoot?.textContent?.trim()).to.equal('ufmLocalizeTest_missing');
	});

	it('leaves a UFM component token inside a resolved term literal', async () => {
		const element = await renderLocalize('ufmLocalizeTest_nestedComponent');
		await waitUntil(
			() => element.shadowRoot?.textContent?.includes('{#ufmLocalizeTest_markup}'),
			'the term was never resolved',
		);

		expect(element.shadowRoot?.querySelector('ufm-localize')).to.be.null;
		expect(element.shadowRoot?.textContent).to.include('{#ufmLocalizeTest_markup}');
	});

	it('sanitises the markup it renders, including an alias that has no term', async () => {
		const element = await renderLocalize('<img src=data:, onerror=console.log(1)>');

		expect(element.shadowRoot?.innerHTML).to.not.include('onerror');
	});

	it('does not render UFM elements that a term contains, so terms cannot nest into a cycle', async () => {
		const element = await renderLocalize('ufmLocalizeTest_nestedElements');
		await waitUntil(() => element.shadowRoot?.textContent?.includes('for more.'), 'the term was never resolved');

		const html = element.shadowRoot?.innerHTML ?? '';
		expect(html.includes('<ufm-localize')).to.be.false;
		expect(html.includes('<umb-ufm-render')).to.be.false;
	});

	it('re-resolves its term when the term set changes after first render', async () => {
		const element = await renderLocalize('ufmLocalizeTest_late');
		expect(element.shadowRoot?.textContent?.trim()).to.equal('ufmLocalizeTest_late');

		umbExtensionsRegistry.register({
			...english,
			alias: 'test.ufm-localize.en.late',
			weight: 200,
			meta: { culture: 'en', localizations: { ufmLocalizeTest: { late: 'Arrived <strong>late</strong>.' } } },
		});

		await waitUntil(() => element.shadowRoot?.querySelector('strong'), 'the term set change was never picked up');
		expect(element.shadowRoot?.querySelector('strong')?.textContent).to.equal('late');
	});
});
