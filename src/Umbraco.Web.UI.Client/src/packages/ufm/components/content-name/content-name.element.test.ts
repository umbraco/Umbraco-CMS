import { UmbUfmRenderContext } from '../ufm-render/ufm-render.context.js';
import { UmbUfmContentNameElement } from './content-name.element.js';
import { expect } from 'vitest';
import { waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';
import { UmbVariantContext } from '@umbraco-cms/backoffice/variant';
import { UmbDocumentItemStore } from '../../../documents/documents/item/repository/document-item.store.js';

const HOME_ID = 'db79156b-3d5b-43d6-ab32-902dc423bec3';

@customElement('umb-test-ufm-content-name-host')
class UmbTestUfmContentNameHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	renderContext = new UmbUfmRenderContext(this);

	constructor() {
		super();
		new UmbDocumentItemStore(this);
	}
}

describe('ufm-content-name', () => {
	let host: UmbTestUfmContentNameHostElement;
	let element: UmbUfmContentNameElement;

	before(async () => {
		await useMockSet('kitchenSink');
	});

	beforeEach(async () => {
		host = new UmbTestUfmContentNameHostElement();
		const variantContext = new UmbVariantContext(host);
		await variantContext.setCulture('en-US');
		await variantContext.setFallbackCulture('en-US');
		await variantContext.setAppCulture('en-US');
		element = new UmbUfmContentNameElement();
		element.alias = 'picker';
		host.appendChild(element);
		document.body.appendChild(host);
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	it('renders the name of the referenced item', async () => {
		host.renderContext.setValue({ picker: HOME_ID });

		await waitUntil(() => element.shadowRoot?.textContent === 'Home', 'the name was never rendered');
	});

	it('renders nothing once the referenced property is cleared', async () => {
		host.renderContext.setValue({ picker: HOME_ID });
		await waitUntil(() => element.shadowRoot?.textContent === 'Home', 'the name was never rendered');

		host.renderContext.setValue({ picker: undefined });
		await element.updateComplete;

		expect(element.shadowRoot?.textContent).to.equal('');
	});
});
