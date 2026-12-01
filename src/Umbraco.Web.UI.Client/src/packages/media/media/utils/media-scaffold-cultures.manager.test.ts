import { UmbMediaScaffoldCulturesManager } from './media-scaffold-cultures.manager.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UmbContextProviderController } from '@umbraco-cms/backoffice/context-api';
import { UMB_APP_LANGUAGE_CONTEXT } from '@umbraco-cms/backoffice/language';
import { UmbMediaTypeDetailRepository } from '@umbraco-cms/backoffice/media-type';

@customElement('test-media-scaffold-cultures-host')
class UmbTestMediaScaffoldCulturesHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbMediaScaffoldCulturesManager', () => {
	let providerHost: UmbTestMediaScaffoldCulturesHostElement;
	let host: UmbTestMediaScaffoldCulturesHostElement;
	let originalRequestByUniques: PropertyDescriptor | undefined;

	const mediaTypes: Record<string, unknown> = {
		invariant: { unique: 'invariant', variesByCulture: false, properties: [] },
		variant: {
			unique: 'variant',
			variesByCulture: true,
			properties: [{ alias: 'umbracoFile', variesByCulture: false }],
		},
		variantFile: {
			unique: 'variantFile',
			variesByCulture: true,
			properties: [{ alias: 'umbracoFile', variesByCulture: true }],
		},
	};

	beforeEach(() => {
		providerHost = document.createElement(
			'test-media-scaffold-cultures-host',
		) as UmbTestMediaScaffoldCulturesHostElement;
		host = document.createElement('test-media-scaffold-cultures-host') as UmbTestMediaScaffoldCulturesHostElement;
		providerHost.appendChild(host);
		document.body.appendChild(providerHost);

		const appLanguageContext = {
			getHostElement: () => providerHost,
			getAppCulture: () => 'en-US',
			getMandatoryLanguages: async () => [{ unique: 'da-DK' }, { unique: 'en-US' }],
		};
		new UmbContextProviderController(providerHost, UMB_APP_LANGUAGE_CONTEXT, appLanguageContext as never);

		originalRequestByUniques = Object.getOwnPropertyDescriptor(
			UmbMediaTypeDetailRepository.prototype,
			'requestByUniques',
		);
		Object.defineProperty(UmbMediaTypeDetailRepository.prototype, 'requestByUniques', {
			configurable: true,
			writable: true,
			value: async (uniques: Array<string>) => ({ data: uniques.map((unique) => mediaTypes[unique]) }),
		});
	});

	afterEach(() => {
		if (originalRequestByUniques) {
			Object.defineProperty(UmbMediaTypeDetailRepository.prototype, 'requestByUniques', originalRequestByUniques);
		} else {
			delete (UmbMediaTypeDetailRepository.prototype as unknown as Record<string, unknown>).requestByUniques;
		}

		providerHost.remove();
	});

	it('looks up a media type again when an earlier lookup failed', async () => {
		let requests = 0;
		Object.defineProperty(UmbMediaTypeDetailRepository.prototype, 'requestByUniques', {
			configurable: true,
			writable: true,
			value: async (uniques: Array<string>) => {
				requests++;
				return requests === 1 ? { data: undefined } : { data: uniques.map((unique) => mediaTypes[unique]) };
			},
		});
		const manager = new UmbMediaScaffoldCulturesManager(host);

		await manager.getCultures('variant');
		const result = await manager.getCultures('variant');

		expect(result.variantCultures).to.deep.equal(['en-US', 'da-DK']);
	});

	it('creates invariant media without a culture', async () => {
		const manager = new UmbMediaScaffoldCulturesManager(host);

		const result = await manager.getCultures('invariant');

		expect(result).to.deep.equal({ variantCultures: [null], fileCultures: [null] });
	});

	it('creates culture variant media in the active culture and every mandatory language', async () => {
		const manager = new UmbMediaScaffoldCulturesManager(host);

		const result = await manager.getCultures('variant');

		expect(result.variantCultures).to.deep.equal(['en-US', 'da-DK']);
	});

	it('stores an uploaded file invariantly when the file does not vary by culture', async () => {
		const manager = new UmbMediaScaffoldCulturesManager(host);

		const result = await manager.getCultures('variant');

		expect(result.fileCultures).to.deep.equal([null]);
	});

	it('stores an uploaded file for each culture when the file varies by culture', async () => {
		const manager = new UmbMediaScaffoldCulturesManager(host);

		const result = await manager.getCultures('variantFile');

		expect(result.fileCultures).to.deep.equal(['en-US', 'da-DK']);
	});
});
