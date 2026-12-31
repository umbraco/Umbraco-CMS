import type { UmbEntityReferenceListElement, UmbEntityReferenceListSource } from './entity-reference-list.element.js';
import './entity-reference-list.element.js';
import type { UmbEntityReferenceRepository } from '../reference/types.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { ManifestApi } from '@umbraco-cms/backoffice/extension-api';
import type { UmbItemRepository } from '@umbraco-cms/backoffice/repository';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';

// Real (non-type) imports so the custom elements used in the shadow DOM are actually defined —
// this component's template relies on them being registered elsewhere in the running app.
import '@umbraco-cms/backoffice/external/uui';
import '@umbraco-cms/backoffice/entity-item';
import '@umbraco-cms/backoffice/localization';

const REFERENCE_REPOSITORY_ALIAS = 'Umb.Test.EntityReferenceList.ReferenceRepository';
const ITEM_REPOSITORY_ALIAS = 'Umb.Test.EntityReferenceList.ItemRepository';

function makeItems(count: number): Array<UmbEntityModel> {
	return Array.from({ length: count }, (_, i) => ({ unique: `item-${i}`, entityType: 'unknown' }));
}

class UmbTestReferenceRepository implements UmbEntityReferenceRepository {
	static referencedByItems: Array<UmbEntityModel> = [];
	static descendantItems: Array<UmbEntityModel> = [];
	// Per-unique overrides, used to tell apart responses for different uniques in the stale-response test below.
	static itemsByUnique: Record<string, Array<UmbEntityModel>> = {};
	static delaysMs: Record<string, number> = {};

	async requestReferencedBy(unique: string, skip = 0, take = 20) {
		const delay = UmbTestReferenceRepository.delaysMs[unique];
		if (delay) await new Promise((resolve) => setTimeout(resolve, delay));

		const items = UmbTestReferenceRepository.itemsByUnique[unique] ?? UmbTestReferenceRepository.referencedByItems;
		return { data: { items: items.slice(skip, skip + take), total: items.length } };
	}

	async requestAreReferenced() {
		return { data: { items: [], total: 0 } };
	}

	async requestDescendantsWithReferences(_unique: string, skip = 0, take = 20) {
		const items = UmbTestReferenceRepository.descendantItems;
		return { data: { items: items.slice(skip, skip + take), total: items.length } };
	}

	destroy() {}
}

class UmbTestItemRepository implements UmbItemRepository<UmbEntityModel> {
	async requestItems(uniques: Array<string>) {
		const items = uniques.map((unique) => ({ unique, entityType: 'unknown' }));
		return { data: items };
	}

	destroy() {}
}

describe('UmbEntityReferenceListElement', () => {
	let element: UmbEntityReferenceListElement;

	beforeAll(() => {
		const referenceManifest: ManifestApi<UmbTestReferenceRepository> = {
			type: 'my-test-type',
			alias: REFERENCE_REPOSITORY_ALIAS,
			name: 'Test Entity Reference Repository',
			api: UmbTestReferenceRepository,
		};
		umbExtensionsRegistry.register(referenceManifest);

		const itemManifest: ManifestApi<UmbTestItemRepository> = {
			type: 'my-test-type',
			alias: ITEM_REPOSITORY_ALIAS,
			name: 'Test Item Repository',
			api: UmbTestItemRepository,
		};
		umbExtensionsRegistry.register(itemManifest);
	});

	afterAll(() => {
		umbExtensionsRegistry.unregister(REFERENCE_REPOSITORY_ALIAS);
		umbExtensionsRegistry.unregister(ITEM_REPOSITORY_ALIAS);
	});

	beforeEach(() => {
		UmbTestReferenceRepository.referencedByItems = [];
		UmbTestReferenceRepository.descendantItems = [];
		UmbTestReferenceRepository.itemsByUnique = {};
		UmbTestReferenceRepository.delaysMs = {};
		element = document.createElement('umb-entity-reference-list') as UmbEntityReferenceListElement;
	});

	afterEach(() => {
		element.remove();
	});

	class UmbTestReferenceRepositoryWithoutOptionalMethods implements UmbEntityReferenceRepository {
		async requestReferencedBy() {
			return { data: { items: [], total: 0 } };
		}
		async requestAreReferenced() {
			return { data: { items: [], total: 0 } };
		}
		destroy() {}
	}

	// Shared by the "reports zero when the repository does not support X" tests below: registers a
	// repository missing the optional method for `source`, and asserts the element falls back to zero
	// rather than erroring.
	async function expectZeroWhenUnsupported(source: UmbEntityReferenceListSource, unique: string, aliasSuffix: string) {
		const alias = `Umb.Test.EntityReferenceList.ReferenceRepository.${aliasSuffix}`;
		const manifest: ManifestApi<UmbTestReferenceRepositoryWithoutOptionalMethods> = {
			type: 'my-test-type',
			alias,
			name: `Test Entity Reference Repository Without ${aliasSuffix}`,
			api: UmbTestReferenceRepositoryWithoutOptionalMethods,
		};
		umbExtensionsRegistry.register(manifest);

		try {
			element.referenceRepositoryAlias = alias;
			element.source = source;
			element.unique = unique;
			document.body.appendChild(element);
			await aTimeout(0);

			expect(element.getTotal()).to.equal(0);
		} finally {
			umbExtensionsRegistry.unregister(alias);
		}
	}

	describe('referencedBy (default source)', () => {
		it('shows the "no references" state when there are none', async () => {
			element.referenceRepositoryAlias = REFERENCE_REPOSITORY_ALIAS;
			element.unique = 'elm-1';
			document.body.appendChild(element);
			await aTimeout(0);

			expect(element.getTotal()).to.equal(0);
			expect(element.shadowRoot?.querySelector('uui-ref-list'), 'no list').to.be.null;
			expect(element.shadowRoot?.querySelector('umb-localize'), 'empty state').to.exist;
		});

		it('paginates once there are more items than fit on a page', async () => {
			UmbTestReferenceRepository.referencedByItems = makeItems(15);
			element.referenceRepositoryAlias = REFERENCE_REPOSITORY_ALIAS;
			element.itemsPerPage = 10;
			element.unique = 'elm-1';
			document.body.appendChild(element);
			await aTimeout(0);

			expect(element.getTotal()).to.equal(15);
			expect(element.shadowRoot?.querySelectorAll('umb-entity-item-ref'), 'first page').to.have.lengthOf(10);
			expect(element.shadowRoot?.querySelector('uui-pagination'), 'pagination shown').to.exist;
		});

		it('reloads when the unique changes', async () => {
			UmbTestReferenceRepository.referencedByItems = makeItems(2);
			element.referenceRepositoryAlias = REFERENCE_REPOSITORY_ALIAS;
			element.unique = 'elm-1';
			document.body.appendChild(element);
			await aTimeout(0);
			expect(element.getTotal()).to.equal(2);

			UmbTestReferenceRepository.referencedByItems = makeItems(5);
			element.unique = 'elm-2';
			await aTimeout(0);

			expect(element.getTotal()).to.equal(5);
		});

		it('clears the previous total immediately when the unique changes, before the new fetch resolves', async () => {
			UmbTestReferenceRepository.referencedByItems = makeItems(2);
			element.referenceRepositoryAlias = REFERENCE_REPOSITORY_ALIAS;
			element.unique = 'elm-1';
			document.body.appendChild(element);
			await aTimeout(0);
			expect(element.getTotal()).to.equal(2);

			UmbTestReferenceRepository.referencedByItems = makeItems(5);
			element.unique = 'elm-2';

			// Before the new fetch has had a chance to resolve, elm-1's stale total must already be gone —
			// not still showing until the new data arrives.
			expect(element.getTotal(), "stale total from the previous entity mustn't still be showing").to.equal(0);

			await aTimeout(0);
			expect(element.getTotal()).to.equal(5);
		});

		it('ignores a stale response that resolves after a newer request has already started', async () => {
			element.referenceRepositoryAlias = REFERENCE_REPOSITORY_ALIAS;
			document.body.appendChild(element);
			await aTimeout(0);

			UmbTestReferenceRepository.delaysMs = { 'elm-1': 30 };
			UmbTestReferenceRepository.itemsByUnique = { 'elm-1': makeItems(1), 'elm-2': makeItems(4) };

			// Move on to 'elm-2' before the slow 'elm-1' response has resolved.
			element.unique = 'elm-1';
			element.unique = 'elm-2';
			await aTimeout(50);

			expect(element.getTotal()).to.equal(4);
			expect(element.shadowRoot?.querySelectorAll('umb-entity-item-ref')).to.have.lengthOf(4);
		});

		it('loads once the reference repository alias is set after the element has already connected', async () => {
			UmbTestReferenceRepository.referencedByItems = makeItems(2);
			element.unique = 'elm-1';
			document.body.appendChild(element);
			await aTimeout(0);

			expect(element.getTotal(), 'nothing to load without an alias yet').to.equal(0);

			element.referenceRepositoryAlias = REFERENCE_REPOSITORY_ALIAS;
			await aTimeout(0);

			expect(element.getTotal()).to.equal(2);
		});
	});

	describe('descendantsWithReferences source', () => {
		it('maps returned uniques through the item repository', async () => {
			UmbTestReferenceRepository.descendantItems = makeItems(3);
			element.referenceRepositoryAlias = REFERENCE_REPOSITORY_ALIAS;
			element.itemRepositoryAlias = ITEM_REPOSITORY_ALIAS;
			element.source = 'descendantsWithReferences';
			element.unique = 'elm-1';
			document.body.appendChild(element);
			await aTimeout(0);

			expect(element.getTotal()).to.equal(3);
			expect(element.shadowRoot?.querySelectorAll('umb-entity-item-ref')).to.have.lengthOf(3);
		});

		it('reports zero when the repository does not support descendants', async () => {
			await expectZeroWhenUnsupported('descendantsWithReferences', 'elm-1', 'NoDescendants');
		});
	});

	describe('items (pre-resolved, statically-paged)', () => {
		it('renders one row per item, without a repository', async () => {
			element.items = makeItems(2);
			document.body.appendChild(element);
			await aTimeout(0);

			expect(element.getTotal()).to.equal(2);
			expect(element.shadowRoot?.querySelectorAll('umb-entity-item-ref')).to.have.lengthOf(2);
		});

		it('paginates the given items locally', async () => {
			element.itemsPerPage = 10;
			element.items = makeItems(15);
			document.body.appendChild(element);
			await aTimeout(0);

			expect(element.getTotal()).to.equal(15);
			expect(element.shadowRoot?.querySelectorAll('umb-entity-item-ref'), 'first page').to.have.lengthOf(10);
			expect(element.shadowRoot?.querySelector('uui-pagination'), 'pagination shown').to.exist;
		});

		it('keeps the given items when a unique is set afterwards, instead of fetching over them', async () => {
			UmbTestReferenceRepository.referencedByItems = makeItems(5);
			element.referenceRepositoryAlias = REFERENCE_REPOSITORY_ALIAS;
			element.items = makeItems(2);
			element.unique = 'elm-1';
			document.body.appendChild(element);
			await aTimeout(0);

			expect(element.getTotal()).to.equal(2);
			expect(element.shadowRoot?.querySelectorAll('umb-entity-item-ref')).to.have.lengthOf(2);
		});

		it('shows the "no references" state when given an empty array', async () => {
			element.items = [];
			document.body.appendChild(element);
			await aTimeout(0);

			expect(element.getTotal()).to.equal(0);
			expect(element.shadowRoot?.querySelector('umb-localize'), 'empty state').to.exist;
		});
	});
});
