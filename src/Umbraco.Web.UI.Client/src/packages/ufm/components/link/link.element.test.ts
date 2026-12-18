import { UmbUfmRenderContext } from '../ufm-render/ufm-render.context.js';
import { UmbUfmLinkElement } from './link.element.js';
import { expect } from 'vitest';
import { waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';

@customElement('umb-test-ufm-link-host')
class UmbTestUfmLinkHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	renderContext = new UmbUfmRenderContext(this);
}

describe('ufm-link', () => {
	let host: UmbTestUfmLinkHostElement;
	let element: UmbUfmLinkElement;

	beforeEach(() => {
		host = new UmbTestUfmLinkHostElement();
		element = new UmbUfmLinkElement();
		element.alias = 'links';
		host.appendChild(element);
		document.body.appendChild(host);
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	it('renders the name of the link', async () => {
		host.renderContext.setValue({ links: [{ name: 'Umbraco', url: 'https://umbraco.com' }] });

		await waitUntil(() => element.shadowRoot?.textContent === 'Umbraco', 'the link name was never rendered');
	});

	it('renders nothing once the referenced property is cleared', async () => {
		host.renderContext.setValue({ links: [{ name: 'Umbraco', url: 'https://umbraco.com' }] });
		await waitUntil(() => element.shadowRoot?.textContent === 'Umbraco', 'the link name was never rendered');

		host.renderContext.setValue({ links: undefined });
		await element.updateComplete;

		expect(element.shadowRoot?.textContent).to.equal('');
	});
});
