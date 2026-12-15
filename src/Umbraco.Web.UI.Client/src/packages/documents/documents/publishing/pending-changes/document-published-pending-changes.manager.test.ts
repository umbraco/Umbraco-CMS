import { expect } from '@open-wc/testing';
import { Observable } from '@umbraco-cms/backoffice/external/rxjs';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UmbDocumentPublishedPendingChangesManager } from './document-published-pending-changes.manager.js';
import { UmbDocumentVariantState } from '../../variant-state.js';
import { type UmbDocumentDetailModel } from '../../types.js';
import { UMB_DOCUMENT_ENTITY_TYPE } from '../../entity.js';

@customElement('test-my-controller-host')
class UmbTestControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbSelectionManager', () => {
	let manager: UmbDocumentPublishedPendingChangesManager;

	beforeEach(() => {
		const hostElement = new UmbTestControllerHostElement();
		manager = new UmbDocumentPublishedPendingChangesManager(hostElement);
	});

	describe('Public API', () => {
		describe('properties', () => {
			it('has a variantsWithChanges property', () => {
				expect(manager).to.have.property('variantsWithChanges').to.be.an.instanceOf(Observable);
			});
		});

		describe('methods', () => {
			it('has a process method', () => {
				expect(manager).to.have.property('process').that.is.a('function');
			});

			it('has a getVariantsWithChanges method', () => {
				expect(manager).to.have.property('getVariantsWithChanges').that.is.a('function');
			});
		});
	});

	describe('process', () => {
		beforeEach(() => {
			const hostElement = new UmbTestControllerHostElement();
			manager = new UmbDocumentPublishedPendingChangesManager(hostElement);
		});

		describe('invariant data', () => {
			let persistedDocument: UmbDocumentDetailModel;
			let publishedDocument: UmbDocumentDetailModel;
			let documentBase: UmbDocumentDetailModel = {
				entityType: UMB_DOCUMENT_ENTITY_TYPE,
				template: null,
				unique: '1',
				documentType: {
					unique: 'document-type-1',
					icon: 'icon-document',
					collection: null,
				},
				isTrashed: false,
				flags: [],
				variants: [
					{
						state: UmbDocumentVariantState.PUBLISHED,
						publishDate: '2023-02-06T15:32:24.957009',
						culture: null,
						name: 'Document 1',
						createDate: '2023-02-06T15:32:05.350038',
						updateDate: '2023-02-06T15:32:24.957009',
						scheduledPublishDate: null,
						scheduledUnpublishDate: null,
						flags: [],
					},
				],
				values: [
					{
						editorAlias: 'Umbraco.TextBox',
						alias: 'prop1',
						culture: null,
						segment: null,
						value: '',
					},
				],
			};

			beforeEach(() => {
				persistedDocument = structuredClone(documentBase);
				publishedDocument = structuredClone(documentBase);
			});

			it('should set variantsWithChanges to an empty array if there are no pending changes', async () => {
				await manager.process({ persistedData: persistedDocument, publishedData: publishedDocument });
				expect(manager.getVariantsWithChanges()).to.be.an('array').that.is.empty;
			});

			it('should have variants with changes when value is updated', async () => {
				persistedDocument.values[0].value = 'value';
				await manager.process({ persistedData: persistedDocument, publishedData: publishedDocument });
				const variantsWithChanges = manager.getVariantsWithChanges();
				expect(variantsWithChanges).to.have.lengthOf(1);
				expect(variantsWithChanges[0].variantId.toString()).to.equal('invariant');
			});

			it('should have variants with changes when name of variant is updated', async () => {
				persistedDocument.variants[0].name = 'Document 1 Updated';
				await manager.process({ persistedData: persistedDocument, publishedData: publishedDocument });
				const variantsWithChanges = manager.getVariantsWithChanges();
				expect(variantsWithChanges).to.have.lengthOf(1);
				expect(variantsWithChanges[0].variantId.toString()).to.equal('invariant');
			});

			it('should not have variants with changes when only template differs', async () => {
				persistedDocument.template = { unique: 'template-1' };
				await manager.process({ persistedData: persistedDocument, publishedData: publishedDocument });
				expect(manager.getVariantsWithChanges()).to.be.an('array').that.is.empty;
			});

			it('should not have variants with changes when only the variant update date differs', async () => {
				persistedDocument.variants[0].updateDate = '2024-01-01T00:00:00.000000';
				await manager.process({ persistedData: persistedDocument, publishedData: publishedDocument });
				expect(manager.getVariantsWithChanges()).to.be.an('array').that.is.empty;
			});

			it('should not mutate the data it is given', async () => {
				persistedDocument.template = { unique: 'template-1' };
				persistedDocument.values[0].value = 'value';
				publishedDocument.template = { unique: 'template-2' };
				const persistedSnapshot = structuredClone(persistedDocument);
				const publishedSnapshot = structuredClone(publishedDocument);

				await manager.process({ persistedData: persistedDocument, publishedData: publishedDocument });

				expect(persistedDocument).to.deep.equal(persistedSnapshot);
				expect(publishedDocument).to.deep.equal(publishedSnapshot);
			});
		});

		describe('variant data', () => {
			let persistedDocument: UmbDocumentDetailModel;
			let publishedDocument: UmbDocumentDetailModel;
			let documentBase: UmbDocumentDetailModel = {
				entityType: UMB_DOCUMENT_ENTITY_TYPE,
				template: null,
				unique: '1',
				documentType: {
					unique: 'document-type-1',
					icon: 'icon-document',
					collection: null,
				},
				isTrashed: false,
				flags: [],
				variants: [
					{
						state: UmbDocumentVariantState.PUBLISHED,
						publishDate: '2023-02-06T15:32:24.957009',
						culture: 'da-DK',
						name: 'Document 1 (da-DK)',
						createDate: '2023-02-06T15:32:05.350038',
						updateDate: '2023-02-06T15:32:24.957009',
						scheduledPublishDate: null,
						scheduledUnpublishDate: null,
						flags: [],
					},
					{
						state: UmbDocumentVariantState.PUBLISHED,
						publishDate: '2023-02-06T15:32:24.957009',
						culture: 'en-US',
						name: 'Document 1 (en-US)',
						createDate: '2023-02-06T15:32:05.350038',
						updateDate: '2023-02-06T15:32:24.957009',
						scheduledPublishDate: null,
						scheduledUnpublishDate: null,
						flags: [],
					},
				],
				// Culture-sorted (da-DK before en-US), matching the order values settle into once merged. [NL]
				values: [
					{
						editorAlias: 'Umbraco.TextBox',
						alias: 'prop1',
						culture: 'da-DK',
						segment: null,
						value: '',
					},
					{
						editorAlias: 'Umbraco.TextBox',
						alias: 'prop1',
						culture: 'en-US',
						segment: null,
						value: '',
					},
				],
			};

			beforeEach(() => {
				persistedDocument = structuredClone(documentBase);
				publishedDocument = structuredClone(documentBase);
			});

			it('should not have variants with changes when there there are no pending changes', async () => {
				await manager.process({ persistedData: persistedDocument, publishedData: publishedDocument });
				expect(manager.getVariantsWithChanges()).to.be.an('array').that.is.empty;
			});

			it('should have variants with changes when value is updated', async () => {
				persistedDocument.values[1].value = 'value (en-US)';
				await manager.process({ persistedData: persistedDocument, publishedData: publishedDocument });
				const variantsWithChanges = manager.getVariantsWithChanges();
				expect(variantsWithChanges).to.have.lengthOf(1);
				expect(variantsWithChanges[0].variantId.toString()).to.equal('en-US');
			});

			it('should have variants with changes when multiple values are updated', async () => {
				persistedDocument.values[0].value = 'value (da-DK)';
				persistedDocument.values[1].value = 'value (en-US)';
				await manager.process({ persistedData: persistedDocument, publishedData: publishedDocument });
				const variantsWithChanges = manager.getVariantsWithChanges();
				expect(variantsWithChanges).to.have.lengthOf(2);
				expect(variantsWithChanges[0].variantId.toString()).to.equal('da-DK');
				expect(variantsWithChanges[1].variantId.toString()).to.equal('en-US');
			});

			it('should have variants with changes when name of variant is updated', async () => {
				persistedDocument.variants[1].name = 'Document 1 (en-US) Updated';
				await manager.process({ persistedData: persistedDocument, publishedData: publishedDocument });
				const variantsWithChanges = manager.getVariantsWithChanges();
				expect(variantsWithChanges).to.have.lengthOf(1);
				expect(variantsWithChanges[0].variantId.toString()).to.equal('en-US');
			});

			it('should have variants with changes when name of multiple variants are updated', async () => {
				persistedDocument.variants[0].name = 'Document 1 (da-DK) Updated';
				persistedDocument.variants[1].name = 'Document 1 (en-US) Updated';
				await manager.process({ persistedData: persistedDocument, publishedData: publishedDocument });
				const variantsWithChanges = manager.getVariantsWithChanges();
				expect(variantsWithChanges).to.have.lengthOf(2);
				expect(variantsWithChanges[0].variantId.toString()).to.equal('da-DK');
				expect(variantsWithChanges[1].variantId.toString()).to.equal('en-US');
			});
		});
	});
});
