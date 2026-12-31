import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UmbVariantId } from '@umbraco-cms/backoffice/variant';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';
import { UmbDocumentPublishingWorkspaceContext } from './document-publishing.workspace-context.js';
import { UmbDocumentWorkspaceContext } from '../../workspace/context/document-workspace.context.js';
import {
	TEST_MANIFESTS,
	UmbTestDocumentWorkspaceHostElement,
} from '../../workspace/context/document-workspace-context.test-utils.js';
import { resetMockHandlers, useMockHandlers } from '../../../../../../mocks/index.js';
import { useServerAssignedDocumentKey } from '../../../../../../mocks/msw-handlers/document/server-assigned-key.js';
import { UMB_DISCARD_CHANGES_MODAL, UmbModalManagerContext } from '@umbraco-cms/backoffice/modal';
import { UmbDocumentPublishingServerDataSource } from '../repository/document-publishing.server.data-source.js';
import { UMB_CONTENT_PUBLISH_MODAL, UmbContentUnpublishEntityAction } from '@umbraco-cms/backoffice/content';
import type {
	ManifestEntityPublishAwareness,
	UmbEntityPublishAwarenessApi,
} from '@umbraco-cms/backoffice/content';
import { UmbDocumentReferenceRepository } from '../../reference/repository/document-reference.repository.js';
import type {
	ManifestPropertyValueEntityReference,
	UmbPropertyValueEntityReferenceResolver,
} from '@umbraco-cms/backoffice/property';
import type { ManifestApi } from '@umbraco-cms/backoffice/extension-api';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';
import type { UmbItemRepository } from '@umbraco-cms/backoffice/repository';
import { umbLanguageMockDb } from '../../../../../../mocks/db/language.db.js';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import {
	UMB_VALIDATION_CONTEXT,
	UmbDataPathPropertyValueQuery,
	type UmbValidationController,
} from '@umbraco-cms/backoffice/validation';
import { UMB_NOTIFICATION_CONTEXT, type UmbNotificationHandler } from '@umbraco-cms/backoffice/notification';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { umbLocalizationRegistry, type ManifestLocalization } from '@umbraco-cms/backoffice/localization';

const { http, HttpResponse } = window.MockServiceWorker;

class UmbTestContextConsumerController extends UmbControllerBase {}

const SERVER_ASSIGNED_KEY = 'a0000000-0000-4000-8000-000000000001';
const VARIANT_DOCUMENT_ID = 'variant-documents-variant-document-id';
const INVARIANT_DOCUMENT_ID = 'variant-documents-invariant-document-id';
const INVARIANT_DOCUMENT_TYPE_ID = 'variant-documents-invariant-document-type-id';
const PARENT_ENTITY = { entityType: 'document', unique: null } as const;
const EN_US = UmbVariantId.Create({ culture: 'en-US', segment: null });
const DA = UmbVariantId.Create({ culture: 'da', segment: null });

/**
 * Forces the value every modal is submitted with while `run` executes. The test host's modal manager
 * submits with whatever value the context holds when `open` returns, so setting it here decides the
 * answer — which the auto-submitting mock alone cannot express.
 */
async function answerModalsWith(value: unknown, run: () => Promise<unknown>): Promise<void> {
	const originalOpen = UmbModalManagerContext.prototype.open;
	UmbModalManagerContext.prototype.open = function (
		this: UmbModalManagerContext,
		...args: Parameters<typeof originalOpen>
	) {
		const modalContext = originalOpen.apply(this, args as never);
		modalContext.setValue(value as never);
		return modalContext;
	} as typeof originalOpen;

	try {
		await run();
	} finally {
		UmbModalManagerContext.prototype.open = originalOpen;
	}
}

/**
 * Counts calls to the publish-with-descendants endpoint while `run` executes.
 */
async function countPublishWithDescendantsCalls(run: () => Promise<unknown>): Promise<number> {
	let calls = 0;
	const originalPublish = UmbDocumentPublishingServerDataSource.prototype.publishWithDescendants;
	UmbDocumentPublishingServerDataSource.prototype.publishWithDescendants = function (...args) {
		calls++;
		return originalPublish.apply(this, args as never);
	};

	try {
		await run();
	} finally {
		UmbDocumentPublishingServerDataSource.prototype.publishWithDescendants = originalPublish;
	}

	return calls;
}

/**
 * Counts calls to the update-and-publish endpoint and to open a modal while `run` executes.
 */
async function countUpdateAndPublishCallsAndModals(
	run: () => Promise<unknown>,
): Promise<{ publishCalls: number; modals: number }> {
	let publishCalls = 0;
	let modals = 0;
	const originalUpdateAndPublish = UmbDocumentPublishingServerDataSource.prototype.updateAndPublish;
	UmbDocumentPublishingServerDataSource.prototype.updateAndPublish = function (...args) {
		publishCalls++;
		return originalUpdateAndPublish.apply(this, args as never);
	};
	const originalOpen = UmbModalManagerContext.prototype.open;
	UmbModalManagerContext.prototype.open = function (
		this: UmbModalManagerContext,
		...args: Parameters<typeof originalOpen>
	) {
		modals++;
		return originalOpen.apply(this, args as never);
	} as typeof originalOpen;

	try {
		await run();
	} finally {
		UmbDocumentPublishingServerDataSource.prototype.updateAndPublish = originalUpdateAndPublish;
		UmbModalManagerContext.prototype.open = originalOpen;
	}

	return { publishCalls, modals };
}

/**
 * Makes the publish-with-descendants endpoint fail while `run` executes, leaving the preceding save
 * to succeed — the split Andy Butland reproduced by returning BadRequest from the controller.
 */
async function withFailingPublish(run: () => Promise<unknown>): Promise<void> {
	const originalPublish = UmbDocumentPublishingServerDataSource.prototype.publishWithDescendants;
	UmbDocumentPublishingServerDataSource.prototype.publishWithDescendants = async () => ({
		error: new Error('Simulated publish failure'),
	});

	try {
		await run();
	} finally {
		UmbDocumentPublishingServerDataSource.prototype.publishWithDescendants = originalPublish;
	}
}

// The publish-with-descendants mock polls once with a one second delay before completing.
describe('UmbDocumentPublishingWorkspaceContext', { timeout: 10000 }, function () {
	let hostElement: UmbTestDocumentWorkspaceHostElement;
	let context: UmbDocumentWorkspaceContext;
	let publishingContext: UmbDocumentPublishingWorkspaceContext;

	beforeAll(() => {
		umbExtensionsRegistry.registerMany(TEST_MANIFESTS);
	});

	afterAll(() => {
		umbExtensionsRegistry.unregisterMany(TEST_MANIFESTS.map((m) => m.alias));
	});

	beforeEach(async () => {
		await useMockSet('documents');
		hostElement = new UmbTestDocumentWorkspaceHostElement();
		document.body.appendChild(hostElement);
		await hostElement.init();
		context = new UmbDocumentWorkspaceContext(hostElement);
		// The workspace element hosts additional workspace contexts on the workspace API itself, so that
		// contexts sharing a context alias resolve against each other correctly. (see UmbWorkspaceElement)
		publishingContext = new UmbDocumentPublishingWorkspaceContext(context);
		await context.load(VARIANT_DOCUMENT_ID);
		await aTimeout(0);
	});

	afterEach(() => {
		document.body.innerHTML = '';
		resetMockHandlers();
	});

	describe('publish with descendants', () => {
		// The action used to publish descendants without saving the document it was invoked from, so any
		// edit made in the workspace was silently discarded by the reload that follows. (#14925)
		it('saves the document it is invoked from', async () => {
			await context.setName('Renamed root', EN_US);
			await context.setPropertyValue('variantText', 'Edited English', EN_US);

			await publishingContext.publishWithDescendants();

			const freshContext = new UmbDocumentWorkspaceContext(hostElement);
			await freshContext.load(VARIANT_DOCUMENT_ID);
			expect(freshContext.getName(EN_US), 'name saved on server').to.equal('Renamed root');
			expect(freshContext.getPropertyValue('variantText', EN_US), 'property saved on server').to.equal(
				'Edited English',
			);
		});

		it('keeps the edit in the workspace after the reload that follows', async () => {
			await context.setName('Renamed root', EN_US);

			await publishingContext.publishWithDescendants();

			expect(context.getName(EN_US)).to.equal('Renamed root');
		});

		// Saving merges the server response into the published variants only, so an edit in a variant that
		// was not selected must survive rather than be replaced by a wholesale reload.
		it('keeps edits in variants that were not published', async () => {
			await context.setPropertyValue('variantText', 'Edited English', EN_US);
			await context.setPropertyValue('variantText', 'Redigeret dansk', DA);

			await answerModalsWith({ selection: [EN_US.toString()], includeUnpublishedDescendants: false }, () =>
				publishingContext.publishWithDescendants(),
			);

			expect(context.getPropertyValue('variantText', DA), 'da edit still in the editor').to.equal('Redigeret dansk');
			expect(
				context.getChangedVariants().some((v) => v.culture === 'da'),
				'da is still reported as changed',
			).to.be.true;
		});

		// The save and the publish are separate calls, so a failing publish must still leave the
		// document saved and the workspace clean rather than dirty against a stale snapshot. (#14925)
		it('leaves the document saved when only the publish fails', async () => {
			await context.setName('Renamed root', EN_US);

			let rejected = false;
			await withFailingPublish(() =>
				publishingContext.publishWithDescendants().then(
					() => undefined,
					() => {
						rejected = true;
					},
				),
			);

			expect(rejected, 'the action reports failure').to.be.true;
			expect(context.getHasUnpersistedChanges(), 'workspace is not left dirty').to.be.false;

			const freshContext = new UmbDocumentWorkspaceContext(hostElement);
			await freshContext.load(VARIANT_DOCUMENT_ID);
			expect(freshContext.getName(EN_US), 'the save survived the failed publish').to.equal('Renamed root');
		});

		// Saving first means the save's mandatory validation now gates the whole operation.
		it('publishes nothing when the document fails mandatory validation', async () => {
			await context.setName('', EN_US);

			const publishCalls = await countPublishWithDescendantsCalls(() =>
				publishingContext.publishWithDescendants().then(
					() => undefined,
					() => undefined,
				),
			);

			expect(publishCalls, 'descendants were not published').to.equal(0);
		});
	});

	describe('save and publish with a single culture', () => {
		beforeEach(async () => {
			// The host loads the languages when it initializes, so the culture must be gone before a new host does.
			hostElement.remove();
			umbLanguageMockDb.delete('da');
			hostElement = new UmbTestDocumentWorkspaceHostElement();
			document.body.appendChild(hostElement);
			await hostElement.init();
			context = new UmbDocumentWorkspaceContext(hostElement);
			publishingContext = new UmbDocumentPublishingWorkspaceContext(context);
			await context.load(VARIANT_DOCUMENT_ID);
			await aTimeout(0);
		});

		it('publishes the culture without asking when the user may write it', async () => {
			await context.setPropertyValue('variantText', 'Edited English', EN_US);

			const { publishCalls, modals } = await countUpdateAndPublishCallsAndModals(() =>
				publishingContext.saveAndPublish(),
			);

			expect(publishCalls, 'published').to.equal(1);
			expect(modals, 'no dialog').to.equal(0);
		});

		it('does not publish a culture the user may not write', async () => {
			context.getIsWritableVariant = () => false;

			const { publishCalls, modals } = await countUpdateAndPublishCallsAndModals(() =>
				publishingContext.saveAndPublish().then(
					() => undefined,
					() => undefined,
				),
			);

			expect(publishCalls, 'not published').to.equal(0);
			expect(modals, 'the dialog shows why').to.equal(1);
		});
	});

	describe('save and publish a new document', () => {
		let createContext: UmbDocumentWorkspaceContext;
		let createPublishingContext: UmbDocumentPublishingWorkspaceContext;

		beforeEach(async () => {
			createContext = new UmbDocumentWorkspaceContext(hostElement);
			createPublishingContext = new UmbDocumentPublishingWorkspaceContext(createContext);
			await createContext.create(PARENT_ENTITY, INVARIANT_DOCUMENT_TYPE_ID);
			createContext.setName('New Test Document');
			await aTimeout(0);
			useServerAssignedDocumentKey(SERVER_ASSIGNED_KEY);
		});

		it('adopts the unique the server assigned', async () => {
			await createPublishingContext.saveAndPublish();

			expect(createContext.getIsNew(), 'workspace is no longer new').to.be.false;
			expect(createContext.getUnique()).to.equal(SERVER_ASSIGNED_KEY);
			expect(createContext.getName(), 'the document was read back by the assigned unique').to.equal(
				'New Test Document',
			);
		});

		it('keeps the unique the server assigned when the read-back fails', async () => {
			createContext.loadWithoutPersist = async () => {
				throw new Error('Simulated read-back failure');
			};

			await createPublishingContext.saveAndPublish();

			expect(createContext.getUnique()).to.equal(SERVER_ASSIGNED_KEY);
		});
	});

	describe('unpublish', () => {
		/**
		 * Stubs out the unpublish entity action — it needs contexts the test host does not provide — so
		 * whether the flow got past the guard is observable, and optionally answers every modal with cancel.
		 */
		async function runUnpublish(options: { cancelModals?: boolean } = {}) {
			const modals: Array<string> = [];
			let reachedUnpublish = false;

			const originalOpen = UmbModalManagerContext.prototype.open;
			UmbModalManagerContext.prototype.open = function (
				this: UmbModalManagerContext,
				...args: Parameters<typeof originalOpen>
			) {
				modals.push(String(args[1]));
				const modalContext = originalOpen.apply(this, args as never);
				if (options.cancelModals) {
					modalContext.reject();
				}
				return modalContext;
			} as typeof originalOpen;

			const originalExecute = UmbContentUnpublishEntityAction.prototype.executeWithResult;
			UmbContentUnpublishEntityAction.prototype.executeWithResult = async function () {
				reachedUnpublish = true;
				return false;
			};

			try {
				await publishingContext.unpublish();
			} finally {
				UmbModalManagerContext.prototype.open = originalOpen;
				UmbContentUnpublishEntityAction.prototype.executeWithResult = originalExecute;
			}

			return { modals, reachedUnpublish };
		}

		// Unpublishing reloads the workspace, which throws away unsaved edits, so the user gets a say.
		it('asks to discard unsaved changes, and unpublishes once discarded', async () => {
			await context.setName('Renamed root', EN_US);

			const { modals, reachedUnpublish } = await runUnpublish();

			expect(modals, 'asked to discard').to.include(UMB_DISCARD_CHANGES_MODAL.toString());
			expect(reachedUnpublish, 'went on to unpublish').to.be.true;
		});

		it('does not unpublish when the discard is cancelled', async () => {
			await context.setName('Renamed root', EN_US);

			const { modals, reachedUnpublish } = await runUnpublish({ cancelModals: true });

			expect(modals, 'asked to discard').to.include(UMB_DISCARD_CHANGES_MODAL.toString());
			expect(reachedUnpublish, 'stopped before unpublishing').to.be.false;
			expect(context.getName(EN_US), 'the edit is untouched').to.equal('Renamed root');
		});

		it('does not ask when there is nothing to discard', async () => {
			const { modals, reachedUnpublish } = await runUnpublish();

			expect(modals, 'no discard prompt').to.not.include(UMB_DISCARD_CHANGES_MODAL.toString());
			expect(reachedUnpublish, 'went straight to unpublishing').to.be.true;
		});
	});

	describe('save and publish — reference-awareness gating for single-variant documents', () => {
		/**
		 * Tracks whether UMB_CONTENT_PUBLISH_MODAL was opened while `run` executes, and immediately rejects
		 * every modal so the flow bails out early (mirrors the cancel path) without needing full rendering.
		 */
		async function runSaveAndPublishTrackingModal(run: () => Promise<unknown>) {
			let opened = false;
			const originalOpen = UmbModalManagerContext.prototype.open;
			UmbModalManagerContext.prototype.open = function (
				this: UmbModalManagerContext,
				...args: Parameters<typeof originalOpen>
			) {
				if (String(args[1]) === UMB_CONTENT_PUBLISH_MODAL.toString()) opened = true;
				const modalContext = originalOpen.apply(this, args as never);
				modalContext.reject();
				return modalContext;
			} as typeof originalOpen;

			try {
				await run();
			} finally {
				UmbModalManagerContext.prototype.open = originalOpen;
			}

			return opened;
		}

		let restores: Array<() => void> = [];

		beforeEach(async () => {
			await context.load(INVARIANT_DOCUMENT_ID);
			await aTimeout(0);
		});

		afterEach(() => {
			restores.forEach((restore) => restore());
			restores = [];
		});

		it('publishes immediately, with no modal, when nothing references this document and no referenced element has pending changes', async () => {
			let published = false;
			const originalUpdateAndPublish = UmbDocumentPublishingServerDataSource.prototype.updateAndPublish;
			restores.push(() => {
				UmbDocumentPublishingServerDataSource.prototype.updateAndPublish = originalUpdateAndPublish;
			});
			UmbDocumentPublishingServerDataSource.prototype.updateAndPublish = async function (...args) {
				published = true;
				return originalUpdateAndPublish.apply(this, args as never);
			};

			const opened = await runSaveAndPublishTrackingModal(() => publishingContext.saveAndPublish());
			expect(opened, 'modal opened').to.be.false;
			expect(published, 'publish went through').to.be.true;
		});

		it('opens the modal when something references this document', async () => {
			const original = UmbDocumentReferenceRepository.prototype.requestReferencedBy;
			restores.push(() => {
				UmbDocumentReferenceRepository.prototype.requestReferencedBy = original;
			});
			UmbDocumentReferenceRepository.prototype.requestReferencedBy = async () => ({
				data: { items: [], total: 1 },
			});

			const opened = await runSaveAndPublishTrackingModal(() => publishingContext.saveAndPublish());
			expect(opened, 'modal opened').to.be.true;
		});

		it('opens the modal when this document references an element that is not fully published', async () => {
			// INVARIANT_DOCUMENT_ID's own property value is a plain `Umbraco.TextBox` — fake a
			// `propertyValueEntityReference` resolver for it so the draft "references" a fake element, plus the
			// `entityPublishAwareness` + item-repository plumbing that turns that reference into a real
			// "needs attention" item.
			const ITEM_REPOSITORY_ALIAS = 'Umb.Test.DocumentPublishingWorkspaceContext.ItemRepository';

			class TestEntityReferenceResolver implements UmbPropertyValueEntityReferenceResolver {
				async resolveEntityReferences(): Promise<Array<UmbEntityModel>> {
					return [{ entityType: 'element', unique: 'other-element-id' }];
				}
				destroy(): void {}
			}
			class TestItemRepository implements UmbItemRepository<UmbEntityModel> {
				async requestItems(uniques: Array<string>) {
					return { data: uniques.map((unique) => ({ entityType: 'element', unique })) };
				}
				destroy(): void {}
			}
			class TestPublishAwarenessApi implements UmbEntityPublishAwarenessApi<UmbEntityModel> {
				needsAttention(): boolean {
					return true;
				}
				destroy(): void {}
			}

			const entityReferenceManifest: ManifestPropertyValueEntityReference = {
				type: 'propertyValueEntityReference',
				name: 'Test Entity Reference Resolver',
				alias: 'Umb.Test.DocumentPublishingWorkspaceContext.EntityReferenceResolver',
				api: TestEntityReferenceResolver,
				forEditorAlias: 'Umbraco.TextBox',
			};
			const itemRepositoryManifest: ManifestApi<TestItemRepository> = {
				type: 'repository',
				name: 'Test Item Repository',
				alias: ITEM_REPOSITORY_ALIAS,
				api: TestItemRepository,
			};
			const publishAwarenessManifest: ManifestEntityPublishAwareness = {
				type: 'entityPublishAwareness',
				name: 'Test Entity Publish Awareness',
				alias: 'Umb.Test.DocumentPublishingWorkspaceContext.PublishAwareness',
				api: TestPublishAwarenessApi,
				forEntityTypes: ['element'],
				meta: { itemRepositoryAlias: ITEM_REPOSITORY_ALIAS },
			};

			umbExtensionsRegistry.register(entityReferenceManifest);
			umbExtensionsRegistry.register(itemRepositoryManifest);
			umbExtensionsRegistry.register(publishAwarenessManifest);
			restores.push(() => {
				umbExtensionsRegistry.unregister(entityReferenceManifest.alias);
				umbExtensionsRegistry.unregister(ITEM_REPOSITORY_ALIAS);
				umbExtensionsRegistry.unregister(publishAwarenessManifest.alias);
			});

			const opened = await runSaveAndPublishTrackingModal(() => publishingContext.saveAndPublish());
			expect(opened, 'modal opened').to.be.true;
		});

		it('opens the modal rather than risk publishing silently when a reference count lookup fails', async () => {
			const original = UmbDocumentReferenceRepository.prototype.requestReferencedBy;
			restores.push(() => {
				UmbDocumentReferenceRepository.prototype.requestReferencedBy = original;
			});
			UmbDocumentReferenceRepository.prototype.requestReferencedBy = async () => {
				throw new Error('Simulated network error');
			};

			const opened = await runSaveAndPublishTrackingModal(() => publishingContext.saveAndPublish());
			expect(opened, 'modal opened').to.be.true;
		});
	});

	describe('save and publish — server invalidProperties', () => {
		const TEST_LOCALIZATION_MANIFEST: ManifestLocalization = {
			type: 'localization',
			alias: 'Umb.Test.DocumentPublishingWorkspaceContext.Localization.En',
			name: 'Test English',
			weight: 100,
			meta: {
				culture: 'en',
				localizations: {
					publish: {
						contentPublishedFailedInvalid:
							'%0% could not be published because these properties: %1% did not pass validation rules.',
					},
				},
			},
		};

		let validation: UmbValidationController;
		let notifications: Array<UmbNotificationHandler>;
		let originalConsoleError: typeof console.error;

		function mockUpdateAndPublishFailure(problemDetails: Record<string, unknown>) {
			useMockHandlers(
				http.put(umbracoPath('/document/:id/update-and-publish'), () =>
					HttpResponse.json(
						{
							type: 'Error',
							title: 'Validation failed',
							status: 400,
							detail: 'One or more property values of the document failed validation.',
							...problemDetails,
						},
						{ status: 400 },
					),
				),
			);
		}

		async function publishCultureExpectingRejection(culture: UmbVariantId): Promise<boolean> {
			let rejected = false;
			await answerModalsWith({ selection: [culture.toString()] }, () =>
				publishingContext.saveAndPublish().catch(() => {
					rejected = true;
				}),
			);
			return rejected;
		}

		function notificationMessages(): Array<string | undefined> {
			return notifications.map(
				(n) => (n.element.firstElementChild as { data?: { message?: string } } | null)?.data?.message,
			);
		}

		beforeAll(() => {
			umbExtensionsRegistry.register(TEST_LOCALIZATION_MANIFEST);
			umbLocalizationRegistry.loadLanguage('en');
		});

		afterAll(() => {
			umbExtensionsRegistry.unregister(TEST_LOCALIZATION_MANIFEST.alias);
		});

		beforeEach(async () => {
			notifications = [];
			const consumer = new UmbTestContextConsumerController(hostElement);
			const consumedValidation = await consumer.consumeContext(UMB_VALIDATION_CONTEXT, () => {}).asPromise();
			if (!consumedValidation) throw new Error('Could not resolve Validation Context');
			validation = consumedValidation;

			const notificationContext = await consumer.consumeContext(UMB_NOTIFICATION_CONTEXT, () => {}).asPromise();
			notificationContext?.notifications.subscribe((items) => {
				notifications = items;
			});

			originalConsoleError = console.error;
			console.error = () => {};
		});

		afterEach(() => {
			console.error = originalConsoleError;
		});

		it('marks each invalid property and names it in the notification', async () => {
			mockUpdateAndPublishFailure({
				operationStatus: 'ContentInvalid',
				invalidProperties: ['text', 'variantText', 'unknownAlias'],
			});

			expect(await publishCultureExpectingRejection(DA), 'publish rejected').to.be.true;

			const pathOf = (alias: string, culture: string | null) =>
				`$.values[${UmbDataPathPropertyValueQuery({ alias, culture, segment: null })}].value`;
			const paths = validation.messages
				.getMessages()
				.filter((m) => m.type === 'server')
				.map((m) => m.path);
			expect(paths).to.have.members([pathOf('text', null), pathOf('variantText', 'da'), pathOf('unknownAlias', null)]);
			expect(notificationMessages()).to.include(
				'Variant Dokument could not be published because these properties: Text, Variant Text, unknownAlias did not pass validation rules.',
			);
		});

		it('does not add validation messages or property notification when 400 has no invalidProperties', async () => {
			mockUpdateAndPublishFailure({
				title: 'Parent not published',
				detail: 'Could not publish the document because its parent was not published.',
				operationStatus: 'PathNotPublished',
			});

			expect(await publishCultureExpectingRejection(DA), 'publish rejected').to.be.true;
			expect(validation.messages.getMessages()).to.have.lengthOf(0);
			expect(notificationMessages().some((m) => m?.includes('did not pass validation rules'))).to.be.false;
		});
	});
});
