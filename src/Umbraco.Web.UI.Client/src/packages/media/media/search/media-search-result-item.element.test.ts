import type { UmbMediaSearchItemModel } from './types.js';
import type { UmbMediaSearchResultItemElement } from './media-search-result-item.element.js';
import './media-search-result-item.element.js';
import { UMB_MEDIA_ENTITY_TYPE } from '../entity.js';
import { expect } from '@open-wc/testing';
import { UMB_APP_LANGUAGE_CONTEXT } from '@umbraco-cms/backoffice/language';
import { UmbContextProviderController } from '@umbraco-cms/backoffice/context-api';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbObjectState, UmbStringState } from '@umbraco-cms/backoffice/observable-api';
import type { UmbSearchResultItemModel } from '@umbraco-cms/backoffice/search';

@customElement('umb-test-media-search-result-item-host')
class UmbTestMediaSearchResultItemHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

class UmbTestAppLanguageContext {
	#host: UmbControllerHost;
	#defaultLanguage = new UmbObjectState<{ unique: string } | undefined>(undefined);
	#currentCulture = new UmbStringState<string | undefined>(undefined);
	readonly appDefaultLanguage = this.#defaultLanguage.asObservable();
	readonly appLanguageCulture = this.#currentCulture.asObservable();

	constructor(host: UmbControllerHost, defaultCulture: string, currentCulture: string) {
		this.#host = host;
		this.#defaultLanguage.setValue({ unique: defaultCulture });
		this.#currentCulture.setValue(currentCulture);
	}

	getHostElement() {
		return this.#host.getHostElement();
	}
}

const createItem = (
	variants: UmbMediaSearchItemModel['variants'],
	ancestors?: UmbMediaSearchItemModel['ancestors'],
): UmbSearchResultItemModel & UmbMediaSearchItemModel => ({
	entityType: UMB_MEDIA_ENTITY_TYPE,
	unique: 'media-1',
	hasChildren: false,
	isTrashed: false,
	mediaType: { unique: 'image', icon: 'icon-picture', collection: null },
	name: variants[0]?.name ?? '',
	parent: null,
	variants,
	ancestors,
	href: '/media-1',
});

const createAncestor = (variants: UmbMediaSearchItemModel['variants']) => ({
	...createItem(variants),
	unique: 'folder-1',
});

const nameOf = (label: HTMLElement) => {
	const name = label.cloneNode(true) as HTMLElement;
	name.querySelector('.ancestors')?.remove();
	return name.textContent?.trim();
};

describe('UmbMediaSearchResultItemElement', () => {
	let host: UmbTestMediaSearchResultItemHostElement;

	async function render(item: UmbSearchResultItemModel & UmbMediaSearchItemModel, currentCulture: string) {
		host = new UmbTestMediaSearchResultItemHostElement();
		document.body.appendChild(host);
		new UmbContextProviderController(
			host,
			UMB_APP_LANGUAGE_CONTEXT,
			new UmbTestAppLanguageContext(host, 'en-US', currentCulture) as never,
		);

		const element = document.createElement('umb-media-search-result-item') as UmbMediaSearchResultItemElement;
		element.item = item;
		host.appendChild(element);
		await element.updateComplete;
		return element.shadowRoot!.querySelector('span')!;
	}

	afterEach(() => host?.remove());

	it('shows the name in the app culture', async () => {
		const label = await render(
			createItem(
				[
					{ name: 'English Name', culture: 'en-US' },
					{ name: 'Danish Name', culture: 'da-DK' },
				],
				[
					createAncestor([
						{ name: 'English Folder', culture: 'en-US' },
						{ name: 'Danish Folder', culture: 'da-DK' },
					]),
				],
			),
			'da-DK',
		);

		expect(nameOf(label)).to.equal('Danish Name');
		expect(label.querySelector('.ancestors')?.textContent).to.equal('Danish Folder');
	});

	it('falls back to the default culture name when the app culture has no name', async () => {
		const label = await render(createItem([{ name: 'English Name', culture: 'en-US' }]), 'da-DK');

		expect(nameOf(label)).to.equal('(English Name)');
	});

	it('shows the invariant name', async () => {
		const label = await render(createItem([{ name: 'Invariant Name', culture: null }]), 'da-DK');

		expect(nameOf(label)).to.equal('Invariant Name');
	});
});
