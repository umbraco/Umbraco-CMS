import { UmbDefaultCollectionMenuContext } from './default-collection-menu.context.js';
import type { ManifestCollectionMenu } from '../extension/types.js';
import { expect } from 'vitest';
import { waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { umbExtensionsRegistry, type ManifestRepository } from '@umbraco-cms/backoffice/extension-registry';
import { UmbApiError, UmbCancelError } from '@umbraco-cms/backoffice/resources';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';

const REPOSITORY_ALIAS = 'Umb.Test.CollectionMenu.Repository';

@customElement('test-default-collection-menu-context-host')
class UmbTestControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

/** Answers every collection request with whatever the test has set as the next response. */
let nextResponse: { data?: { items: Array<{ unique: string }>; total: number }; error?: Error } = {};

class UmbTestCollectionRepository extends UmbControllerBase {
	async requestCollection() {
		return nextResponse;
	}
}

describe('UmbDefaultCollectionMenuContext', () => {
	let host: UmbTestControllerHostElement;
	let context: UmbDefaultCollectionMenuContext;
	let currentError: Error | undefined;

	beforeEach(() => {
		umbExtensionsRegistry.register({
			type: 'repository',
			alias: REPOSITORY_ALIAS,
			name: 'Test Collection Repository',
			api: UmbTestCollectionRepository,
		} as ManifestRepository);

		host = new UmbTestControllerHostElement();
		document.body.appendChild(host);
		currentError = undefined;
	});

	afterEach(() => {
		document.body.removeChild(host);
		umbExtensionsRegistry.unregister(REPOSITORY_ALIAS);
	});

	const create = () => {
		context = new UmbDefaultCollectionMenuContext(host);
		context.error.subscribe((error) => (currentError = error));
		context.manifest = {
			type: 'collectionMenu',
			alias: 'Umb.Test.CollectionMenu',
			name: 'Test Collection Menu',
			meta: { collectionRepositoryAlias: REPOSITORY_ALIAS },
		} as ManifestCollectionMenu;
	};

	it('exposes the error when the items fail to load', async () => {
		const error = new UmbApiError('Forbidden', 403, null, { title: 'Forbidden', status: 403, type: 'Error' });
		nextResponse = { error };

		create();

		await waitUntil(() => currentError !== undefined, 'The load error was never exposed');
		expect(currentError).to.equal(error);
	});

	it('does not expose an error when the items load', async () => {
		nextResponse = { data: { items: [{ unique: '1' }], total: 1 } };
		let items: Array<unknown> = [];

		create();
		context.items.subscribe((value) => (items = value));

		await waitUntil(() => items.length === 1, 'The items never loaded');
		expect(currentError).to.be.undefined;
	});

	it('does not treat a cancelled request as an error', async () => {
		nextResponse = { error: new UmbCancelError('Request aborted') };

		create();
		await new Promise((resolve) => setTimeout(resolve, 50));

		expect(currentError).to.be.undefined;
	});
});
