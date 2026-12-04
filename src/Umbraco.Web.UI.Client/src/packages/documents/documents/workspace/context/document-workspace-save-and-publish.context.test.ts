import { umbDocumentMockDb } from '../../../../../../mocks/db/document.db.js';
import type {
	UpdateAndPublishDocumentRequestModel,
	UpdateDocumentRequestModel,
} from '@umbraco-cms/backoffice/external/backend-api';
import { expect } from '@open-wc/testing';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UmbPreviewController } from '@umbraco-cms/backoffice/preview';
import { UmbVariantId, umbExpandVariantIdsWithSegmentOptions } from '@umbraco-cms/backoffice/variant';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';
import { UmbDocumentWorkspaceContext } from './document-workspace.context.js';
import { TEST_MANIFESTS, UmbTestDocumentWorkspaceHostElement } from './document-workspace-context.test-utils.js';
import { UmbDocumentServerDataSource } from '../../repository/detail/document-detail.server.data-source.js';
import { UmbDocumentPublishingServerDataSource } from '../../publishing/repository/document-publishing.server.data-source.js';

const VARIANT_DOCUMENT_ID = 'variant-documents-variant-document-id';
const SEGMENT_VARIANT_DOCUMENT_ID = 'variant-documents-segment-variant-document-id';
const EN_US = UmbVariantId.Create({ culture: 'en-US', segment: null });
const DA = UmbVariantId.Create({ culture: 'da', segment: null });

const DA_ORIGINAL = 'Dette er den danske varianttekst.';

const PRESET_ALIAS = 'Umb.Test.Document.TextPreset';

function createDocumentWithPreset(hasDanishVariant: boolean) {
	const id = 'document-with-property-preset';
	const document = umbDocumentMockDb.read(VARIANT_DOCUMENT_ID)!;
	umbDocumentMockDb.create({
		...document,
		id,
		variants: document.variants.filter((variant) => hasDanishVariant || variant.culture !== DA.culture),
		values: document.values.filter((value) => value.culture !== DA.culture),
	});

	umbExtensionsRegistry.register({
		type: 'propertyValuePreset',
		alias: PRESET_ALIAS,
		name: 'Test Text Preset',
		forPropertyEditorUiAlias: 'Umb.PropertyEditorUi.TextBox',
		api: class {
			async processValue(value: string | undefined) {
				return value ?? 'Preset text';
			}

			destroy() {}
		},
	});
	return id;
}

/**
 * Reproduces the save-and-publish orchestration that the publishing workspace context performs
 * (#performSaveAndPublish): build the save data, then drive performCreateOrUpdate with a persist strategy
 * that performs the combined update-and-publish call. Published variants take the server values, while
 * only the selected variants will be updated in draft data, leaving the not selected draft variants unchanged. These scenarios use an existing (non-new) document, so the
 * update path is used.
 */
async function saveAndPublish(
	context: UmbDocumentWorkspaceContext,
	publishingDataSource: UmbDocumentPublishingServerDataSource,
	variantIds: Array<UmbVariantId>,
) {
	variantIds = umbExpandVariantIdsWithSegmentOptions(variantIds, await context.getVariantOptions());
	const saveData = await context.constructSaveData(variantIds);
	await context.performCreateOrUpdate(variantIds, saveData, {
		update: async (data, ids) => {
			await publishingDataSource.updateAndPublish(data, ids);
			return context.loadWithoutPersist();
		},
	});
}

describe('UmbDocumentWorkspaceContext (save & publish data state)', () => {
	let hostElement: UmbTestDocumentWorkspaceHostElement;
	let context: UmbDocumentWorkspaceContext;
	let publishingDataSource: UmbDocumentPublishingServerDataSource;

	before(() => {
		umbExtensionsRegistry.registerMany(TEST_MANIFESTS);
	});

	after(() => {
		umbExtensionsRegistry.unregisterMany(TEST_MANIFESTS.map((m) => m.alias));
	});

	beforeEach(async () => {
		await useMockSet('documents');
		hostElement = new UmbTestDocumentWorkspaceHostElement();
		document.body.appendChild(hostElement);
		await hostElement.init();
		context = new UmbDocumentWorkspaceContext(hostElement);
		publishingDataSource = new UmbDocumentPublishingServerDataSource(hostElement);
		await context.load(VARIANT_DOCUMENT_ID);
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	it('keeps an unpublished but edited variant dirty after publishing another variant (#68071)', async () => {
		await context.setPropertyValue('variantText', 'Edited English', EN_US);
		await context.setPropertyValue('variantText', 'Redigeret dansk', DA);

		await saveAndPublish(context, publishingDataSource, [EN_US]);

		// Danish was edited but not published, so it must remain dirty in the current data state.
		expect(context.getPropertyValue('variantText', DA)).to.equal('Redigeret dansk');
		const changed = context.getChangedVariants();
		expect(
			changed.some((v) => v.culture === 'da'),
			'da is still reported as a changed variant',
		).to.be.true;

		// English was published, so it should now be clean (current matches persisted).
		expect(context.getPropertyValue('variantText', EN_US)).to.equal('Edited English');
		expect(
			changed.some((v) => v.culture === 'en-US'),
			'en-US is no longer a changed variant',
		).to.be.false;
	});

	it('persists only the published variant on the server', async () => {
		await context.setPropertyValue('variantText', 'Edited English', EN_US);
		await context.setPropertyValue('variantText', 'Redigeret dansk', DA);

		await saveAndPublish(context, publishingDataSource, [EN_US]);

		const freshContext = new UmbDocumentWorkspaceContext(hostElement);
		await freshContext.load(VARIANT_DOCUMENT_ID);
		expect(freshContext.getPropertyValue('variantText', EN_US), 'en-US saved on server').to.equal('Edited English');
		expect(freshContext.getPropertyValue('variantText', DA), 'da not saved on server').to.equal(DA_ORIGINAL);
	});

	for (const hasDanishVariant of [false, true]) {
		it(`only sends the Danish preset if the Danish variant exists (exists: ${hasDanishVariant})`, async () => {
			const id = createDocumentWithPreset(hasDanishVariant);

			let request: UpdateAndPublishDocumentRequestModel | undefined;
			const publishing = umbDocumentMockDb.publishing;
			const original = publishing.updateAndPublish;
			publishing.updateAndPublish = function (id, data) {
				request = data;
				return original.call(this, id, data);
			};

			try {
				await context.load(id);
				expect(context.getPropertyValue('variantText', DA)).to.equal('Preset text');
				await context.setPropertyValue('variantText', 'Edited English', EN_US);

				await saveAndPublish(context, publishingDataSource, [EN_US]);

				expect(request?.culturesToPublish).to.deep.equal(['en-US']);
				expect(
					request?.values.find((value) => value.alias === 'variantText' && value.culture === DA.culture)?.value,
				).to.equal(hasDanishVariant ? 'Preset text' : undefined);
				expect(request?.values.find((value) => value.alias === 'text' && value.culture === null)?.value).to.equal(
					'This invariant text is shared across all cultures.',
				);
			} finally {
				publishing.updateAndPublish = original;
				umbExtensionsRegistry.unregister(PRESET_ALIAS);
			}
		});
	}

	it('omits the preset for an absent culture when saving before preview', async () => {
		const id = createDocumentWithPreset(false);
		const detail = umbDocumentMockDb.detail;
		const originalUpdate = detail.update;
		const originalPreview = UmbPreviewController.prototype.preview;
		let request: UpdateDocumentRequestModel | undefined;
		detail.update = function (id, data) {
			request = data;
			return originalUpdate.call(this, id, data);
		};
		UmbPreviewController.prototype.preview = async () => {};

		try {
			await context.load(id);
			expect(context.getPropertyValue('variantText', DA)).to.equal('Preset text');
			await context.setPropertyValue('variantText', 'Edited English', EN_US);

			await context.saveAndPreview();

			expect(
				request?.values.find((value) => value.alias === 'variantText' && value.culture === EN_US.culture)?.value,
			).to.equal('Edited English');
			expect(request?.values.some((value) => value.culture === DA.culture)).to.be.false;
		} finally {
			detail.update = originalUpdate;
			UmbPreviewController.prototype.preview = originalPreview;
			umbExtensionsRegistry.unregister(PRESET_ALIAS);
		}
	});

	it('uses the combined update-and-publish call, not the save-only update endpoint', async () => {
		let updateAndPublishCalls = 0;
		let updateCalls = 0;
		const originalUpdateAndPublish = UmbDocumentPublishingServerDataSource.prototype.updateAndPublish;
		const originalUpdate = UmbDocumentServerDataSource.prototype.update;
		UmbDocumentPublishingServerDataSource.prototype.updateAndPublish = function (...args) {
			updateAndPublishCalls++;
			return originalUpdateAndPublish.apply(this, args as never);
		};
		UmbDocumentServerDataSource.prototype.update = function (...args) {
			updateCalls++;
			return originalUpdate.apply(this, args as never);
		};

		try {
			await context.setPropertyValue('variantText', 'Edited English', EN_US);
			const saveData = await context.constructSaveData([EN_US]);
			await publishingDataSource.updateAndPublish(saveData, [EN_US]);
		} finally {
			UmbDocumentPublishingServerDataSource.prototype.updateAndPublish = originalUpdateAndPublish;
			UmbDocumentServerDataSource.prototype.update = originalUpdate;
		}

		expect(updateAndPublishCalls, 'update-and-publish called once').to.equal(1);
		expect(updateCalls, 'the plain update (save-only) endpoint is not called').to.equal(0);
	});
});

describe('UmbDocumentWorkspaceContext (save & publish data state, segment variance)', () => {
	let hostElement: UmbTestDocumentWorkspaceHostElement;
	let context: UmbDocumentWorkspaceContext;
	let publishingDataSource: UmbDocumentPublishingServerDataSource;

	before(() => {
		umbExtensionsRegistry.registerMany(TEST_MANIFESTS);
	});

	after(() => {
		umbExtensionsRegistry.unregisterMany(TEST_MANIFESTS.map((m) => m.alias));
	});

	beforeEach(async () => {
		await useMockSet('documents');
		hostElement = new UmbTestDocumentWorkspaceHostElement();
		document.body.appendChild(hostElement);
		await hostElement.init();
		context = new UmbDocumentWorkspaceContext(hostElement);
		publishingDataSource = new UmbDocumentPublishingServerDataSource(hostElement);
		await context.load(SEGMENT_VARIANT_DOCUMENT_ID);
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	it('transfers every segment of the saved culture, not just the explicitly selected variant', async () => {
		const s1 = new UmbVariantId(null, 's1');
		await context.setPropertyValue('segmentText', 'Updated segment 1 text', s1);

		// Only the default (culture-invariant, segment-invariant) variant is ever offered for selection when a
		// document does not vary by culture; segments of that culture are carried along transparently.
		await saveAndPublish(context, publishingDataSource, [UmbVariantId.INVARIANT]);

		expect(context.getPropertyValue('segmentText', s1)).to.equal('Updated segment 1 text');
		expect(context.getHasUnpersistedChanges(), 'no unpersisted changes remain after the save').to.be.false;
	});
});
