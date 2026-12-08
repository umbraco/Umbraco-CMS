import { expect } from '@open-wc/testing';
import { UmbVariantId } from '@umbraco-cms/backoffice/variant';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbId } from '@umbraco-cms/backoffice/id';
import { DocumentService } from '@umbraco-cms/backoffice/external/backend-api';
import { UmbDocumentServerDataSource } from '../../repository/detail/document-detail.server.data-source.js';
import { UmbDocumentPublishingServerDataSource } from './document-publishing.server.data-source.js';
import { resetMockHandlers, useMockHandlers } from '../../../../../../mocks/index.js';
import { useServerAssignedDocumentKey } from '../../../../../../mocks/msw-handlers/document/server-assigned-key.js';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import type { PublishDocumentWithDescendantsRequestModel } from '@umbraco-cms/backoffice/external/backend-api';

const { http, HttpResponse } = window.MockServiceWorker;

const SERVER_ASSIGNED_KEY = 'a0000000-0000-4000-8000-000000000001';
const VARIANT_DOCUMENT_ID = 'variant-documents-variant-document-id';
const INVARIANT_DOCUMENT_ID = 'variant-documents-invariant-document-id';

@customElement('umb-test-document-publishing-data-source-host')
class UmbTestHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbDocumentPublishingServerDataSource (create/update-and-publish)', () => {
	let hostElement: UmbTestHostElement;
	// The detail data source is used only to read the document back and assert the published outcome,
	// since the and-publish endpoints return no document body.
	let detailDataSource: UmbDocumentServerDataSource;
	let publishingDataSource: UmbDocumentPublishingServerDataSource;

	beforeEach(async () => {
		await useMockSet('documents');
		hostElement = new UmbTestHostElement();
		document.body.appendChild(hostElement);
		detailDataSource = new UmbDocumentServerDataSource(hostElement);
		publishingDataSource = new UmbDocumentPublishingServerDataSource(hostElement);
	});

	afterEach(() => {
		document.body.innerHTML = '';
		resetMockHandlers();
	});

	describe('createAndPublish', () => {
		it('creates a new document and publishes only the requested culture', async () => {
			// Use an existing document as a valid model template, with a fresh unique so it is created anew.
			const { data: template } = await detailDataSource.read(VARIANT_DOCUMENT_ID);
			expect(template, 'precondition: template document loads').to.exist;
			const newId = UmbId.new();
			const newModel = { ...template!, unique: newId };

			const da = UmbVariantId.Create({ culture: 'da', segment: null });
			const { error } = await publishingDataSource.createAndPublish(newModel, [da], null);
			expect(error).to.be.undefined;

			const { data: created } = await detailDataSource.read(newId);
			const daVariant = created!.variants.find((v) => v.culture === 'da');
			expect(daVariant?.state, 'the requested culture (da) is Published').to.equal('Published');
		});

		it('returns the key of the created document', async () => {
			const { data: template } = await detailDataSource.read(VARIANT_DOCUMENT_ID);
			const newId = UmbId.new();
			const da = UmbVariantId.Create({ culture: 'da', segment: null });

			const { data } = await publishingDataSource.createAndPublish({ ...template!, unique: newId }, [da], null);

			expect(data).to.equal(newId);
		});

		it('returns the key the server assigned when it differs from the requested one', async () => {
			useServerAssignedDocumentKey(SERVER_ASSIGNED_KEY);
			const { data: template } = await detailDataSource.read(VARIANT_DOCUMENT_ID);
			const da = UmbVariantId.Create({ culture: 'da', segment: null });

			const { data } = await publishingDataSource.createAndPublish({ ...template!, unique: UmbId.new() }, [da], null);

			expect(data).to.equal(SERVER_ASSIGNED_KEY);
		});
	});

	describe('updateAndPublish', () => {
		it('publishes only the requested culture', async () => {
			const { data: model } = await detailDataSource.read(VARIANT_DOCUMENT_ID);
			expect(model, 'precondition: document loads').to.exist;

			// da starts as Draft; publishing only da should leave en-US untouched.
			const daVariantId = UmbVariantId.Create({ culture: 'da', segment: null });
			const { error } = await publishingDataSource.updateAndPublish(model!, [daVariantId]);
			expect(error).to.be.undefined;

			const { data: updated } = await detailDataSource.read(VARIANT_DOCUMENT_ID);
			const da = updated!.variants.find((v) => v.culture === 'da');
			const enUs = updated!.variants.find((v) => v.culture === 'en-US');
			expect(da?.state, 'da becomes Published').to.equal('Published');
			expect(enUs?.state, 'en-US is unaffected (was already Published)').to.equal('Published');
		});

		it('does not publish a culture that was not requested', async () => {
			// A fresh mock set where da is Draft.
			const { data: model } = await detailDataSource.read(VARIANT_DOCUMENT_ID);
			const enUs = UmbVariantId.Create({ culture: 'en-US', segment: null });

			const { error } = await publishingDataSource.updateAndPublish(model!, [enUs]);
			expect(error).to.be.undefined;

			const { data: updated } = await detailDataSource.read(VARIANT_DOCUMENT_ID);
			const da = updated!.variants.find((v) => v.culture === 'da');
			expect(da?.state, 'da stays Draft when only en-US is published').to.equal('Draft');
		});
	});

	describe('invariant update-and-publish', () => {
		it('publishes the invariant variant using an empty culturesToPublish array', async () => {
			const { data: model } = await detailDataSource.read(INVARIANT_DOCUMENT_ID);
			expect(model, 'precondition: invariant document loads').to.exist;

			const invariant = UmbVariantId.CreateInvariant();
			const { error } = await publishingDataSource.updateAndPublish(model!, [invariant]);
			expect(error).to.be.undefined;

			const { data: updated } = await detailDataSource.read(INVARIANT_DOCUMENT_ID);
			const variant = updated!.variants.find((v) => v.culture === null);
			expect(variant?.state, 'the invariant variant is Published').to.equal('Published');
		});
	});

	describe('publishWithDescendants', () => {
		/**
		 * Captures the cultures sent to the publish-with-descendants endpoint. The endpoint responds with an
		 * error so the data source returns without polling for the result.
		 * @param {Array<UmbVariantId>} variantIds - The variants to publish.
		 * @returns {Promise<Array<string> | undefined>} The cultures in the request body.
		 */
		async function captureCultures(variantIds: Array<UmbVariantId>): Promise<Array<string> | undefined> {
			let cultures: Array<string> | undefined;
			useMockHandlers(
				http.put(umbracoPath('/document/:id/publish-with-descendants'), async ({ request }) => {
					cultures = ((await request.json()) as PublishDocumentWithDescendantsRequestModel).cultures;
					return new HttpResponse(null, { status: 400 });
				}),
			);
			await publishingDataSource.publishWithDescendants(INVARIANT_DOCUMENT_ID, variantIds, false);
			return cultures;
		}

		it('sends each culture once when the invariant culture is selected with its segments', async () => {
			const cultures = await captureCultures([
				UmbVariantId.CreateInvariant(),
				UmbVariantId.Create({ culture: null, segment: 'vip' }),
				UmbVariantId.Create({ culture: null, segment: 'members' }),
			]);

			expect(cultures).to.deep.equal(['invariant']);
		});

		it('sends each culture once when cultures are selected with their segments', async () => {
			const cultures = await captureCultures([
				UmbVariantId.Create({ culture: 'en-US', segment: null }),
				UmbVariantId.Create({ culture: 'en-US', segment: 'vip' }),
				UmbVariantId.Create({ culture: 'da', segment: null }),
				UmbVariantId.Create({ culture: 'da', segment: 'vip' }),
			]);

			expect(cultures).to.deep.equal(['en-US', 'da']);
		});
	});
});

describe('UmbDocumentPublishingServerDataSource (ancestorVariantStates)', () => {
	let hostElement: UmbTestHostElement;
	let publishingDataSource: UmbDocumentPublishingServerDataSource;
	const originalAncestors = DocumentService.getItemDocumentAncestors;

	const makeAncestor = (id: string, variants: Array<{ culture: string | null; state: string }>) => ({
		id,
		documentType: { id: `dt-${id}`, icon: 'icon-folder', collection: null },
		hasChildren: true,
		isProtected: false,
		isTrashed: false,
		parent: null,
		variants: variants.map((variant) => ({ ...variant, name: id, flags: [] })),
		flags: [],
	});

	beforeEach(() => {
		hostElement = new UmbTestHostElement();
		document.body.appendChild(hostElement);
		publishingDataSource = new UmbDocumentPublishingServerDataSource(hostElement);
	});

	afterEach(() => {
		(DocumentService as any).getItemDocumentAncestors = originalAncestors;
		hostElement.remove();
	});

	it('maps each ancestor to the culture and state of its variants', async () => {
		(DocumentService as any).getItemDocumentAncestors = () =>
			Promise.resolve({
				data: [
					{
						id: 'child',
						ancestors: [
							makeAncestor('grandparent', [{ culture: null, state: 'Published' }]),
							makeAncestor('parent', [
								{ culture: 'en-US', state: 'Published' },
								{ culture: 'da-DK', state: 'Draft' },
							]),
						],
					},
				],
			});

		const { data, error } = await publishingDataSource.ancestorVariantStates('child');

		expect(error).to.be.undefined;
		expect(data).to.deep.equal([
			{ variants: [{ culture: null, state: 'Published' }] },
			{
				variants: [
					{ culture: 'en-US', state: 'Published' },
					{ culture: 'da-DK', state: 'Draft' },
				],
			},
		]);
	});

	it('returns no ancestors when the response has no entry for the document', async () => {
		(DocumentService as any).getItemDocumentAncestors = () => Promise.resolve({ data: [] });

		const { data } = await publishingDataSource.ancestorVariantStates('child');

		expect(data).to.deep.equal([]);
	});
});
