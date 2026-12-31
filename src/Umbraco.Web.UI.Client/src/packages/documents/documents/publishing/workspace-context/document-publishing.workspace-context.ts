import { UMB_DOCUMENT_WORKSPACE_CONTEXT } from '../../workspace/context/document-workspace.context-token.js';
import type {
	UmbDocumentDetailModel,
	UmbDocumentVariantOptionModel,
	UmbDocumentVariantPublishModel,
} from '../../types.js';
import { UmbDocumentPublishingRepository } from '../repository/index.js';
import { UmbDocumentPublishedPendingChangesManager } from '../pending-changes/index.js';
import { computeAncestorPublishCoverage } from '../utils.js';
import { UMB_DOCUMENT_SCHEDULE_MODAL } from '../schedule-publish/constants.js';
import { UMB_DOCUMENT_REFERENCE_REPOSITORY_ALIAS } from '../../reference/repository/constants.js';
import { UMB_DOCUMENT_ITEM_REPOSITORY_ALIAS } from '../../item/repository/constants.js';
import type { UmbDocumentAncestorPublishCoverageModel } from '../schedule-publish/types.js';
import { UMB_DOCUMENT_PUBLISH_WITH_DESCENDANTS_MODAL } from '../publish-with-descendants/constants.js';
import { UmbDocumentUnpublishManifestEntityActionMeta } from '../unpublish/entity-action/constants.js';
import { UMB_DOCUMENT_ENTITY_TYPE, UMB_DOCUMENT_WORKSPACE_ALIAS } from '../../constants.js';
import { UmbDocumentVariantState } from '../../variant-state.js';
import { UMB_DOCUMENT_PUBLISHING_WORKSPACE_CONTEXT } from './document-publishing.workspace-context.token.js';
import { UMB_DOCUMENT_PUBLISHING_SHORTCUT_UNIQUE } from './constants.js';
import { observeMultiple } from '@umbraco-cms/backoffice/observable-api';
import { UMB_DISCARD_CHANGES_MODAL, umbOpenModal } from '@umbraco-cms/backoffice/modal';
import {
	UMB_CONTENT_PUBLISH_MODAL,
	UmbContentReferencedEntitiesManager,
	UmbContentUnpublishEntityAction,
} from '@umbraco-cms/backoffice/content';
import { UmbEntityReferenceCountManager } from '@umbraco-cms/backoffice/relations';
import { UmbContextBase } from '@umbraco-cms/backoffice/class-api';
import { UmbLocalizationController } from '@umbraco-cms/backoffice/localization-api';
import {
	UmbRequestReloadChildrenOfEntityEvent,
	UmbRequestReloadStructureForEntityEvent,
} from '@umbraco-cms/backoffice/entity-action';
import { UmbVariantId, umbExpandVariantIdsWithSegmentOptions } from '@umbraco-cms/backoffice/variant';
import { UMB_ACTION_EVENT_CONTEXT } from '@umbraco-cms/backoffice/action';
import { UmbApiError, apiErrorWasNotified } from '@umbraco-cms/backoffice/resources';
import { UMB_VALIDATION_CONTEXT, UmbDataPathPropertyValueQuery } from '@umbraco-cms/backoffice/validation';
import { UMB_NOTIFICATION_CONTEXT } from '@umbraco-cms/backoffice/notification';
import type { UmbNotificationColor } from '@umbraco-cms/backoffice/notification';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbEntityModel, UmbEntityUnique } from '@umbraco-cms/backoffice/entity';
import { notifyWorkspaceActionStarting } from '@umbraco-cms/backoffice/workspace';
import type {
	UmbPublishableWorkspaceContext,
	UmbWorkspaceActionExecutionOptions,
} from '@umbraco-cms/backoffice/workspace';

interface UmbDocumentPublishWithDescendantsArgs {
	workspaceContext: typeof UMB_DOCUMENT_WORKSPACE_CONTEXT.TYPE;
	unique: string;
	entityType: string;
	variantIds: Array<UmbVariantId>;
	saveData: UmbDocumentDetailModel;
	includeUnpublishedDescendants: boolean;
}

export class UmbDocumentPublishingWorkspaceContext extends UmbContextBase implements UmbPublishableWorkspaceContext {
	/**
	 * Manages the pending changes for the published document.
	 * @memberof UmbDocumentPublishingWorkspaceContext
	 */
	public readonly publishedPendingChanges = new UmbDocumentPublishedPendingChangesManager(this);

	/**
	 * Tracks how many items reference this document, so the publish flow can decide whether the confirmation
	 * dialog has anything to say for a single-variant document (it always has something to say once there are
	 * multiple variants to choose between). Loaded lazily, at the point of publishing/scheduling.
	 * @memberof UmbDocumentPublishingWorkspaceContext
	 */
	public readonly referenceCount = new UmbEntityReferenceCountManager(this, {
		referenceRepositoryAlias: UMB_DOCUMENT_REFERENCE_REPOSITORY_ALIAS,
		prefetch: false,
	});

	/**
	 * Resolves the elements this document directly references (via its draft property values) that are not
	 * fully published, for the same publish-confirmation decision as {@link referenceCount}.
	 * @memberof UmbDocumentPublishingWorkspaceContext
	 */
	readonly #referencedEntities = new UmbContentReferencedEntitiesManager(this);

	#init: Promise<unknown>;
	#documentWorkspaceContext?: typeof UMB_DOCUMENT_WORKSPACE_CONTEXT.TYPE;
	#eventContext?: typeof UMB_ACTION_EVENT_CONTEXT.TYPE;
	#publishingRepository = new UmbDocumentPublishingRepository(this);
	#publishedDocumentData?: UmbDocumentDetailModel;
	#loadingPublishedData = false;
	#currentUnique?: UmbEntityUnique;
	#variesByCulture?: boolean;
	#notificationContext?: typeof UMB_NOTIFICATION_CONTEXT.TYPE;
	#validationContext?: typeof UMB_VALIDATION_CONTEXT.TYPE;
	readonly #localize = new UmbLocalizationController(this);

	workspaceAlias = UMB_DOCUMENT_WORKSPACE_ALIAS;

	constructor(host: UmbControllerHost) {
		super(host, UMB_DOCUMENT_PUBLISHING_WORKSPACE_CONTEXT);

		this.#init = Promise.all([
			this.consumeContext(UMB_DOCUMENT_WORKSPACE_CONTEXT, async (context) => {
				if (this.#documentWorkspaceContext) {
					// remove shortcut:
					this.#documentWorkspaceContext.view.shortcuts.removeOne(UMB_DOCUMENT_PUBLISHING_SHORTCUT_UNIQUE);
				}
				this.#documentWorkspaceContext = context;
				this.#documentWorkspaceContext?.view.shortcuts.addOne({
					unique: UMB_DOCUMENT_PUBLISHING_SHORTCUT_UNIQUE,
					label: '#buttons_saveAndPublish',
					key: 'p',
					modifier: true,
					action: () => this.saveAndPublish(),
				});
				this.#initPendingChanges();
			})
				.asPromise({ preventTimeout: true })
				.catch(() => {
					// If the context is not available, we can assume that the context is not available.
					this.#documentWorkspaceContext = undefined;
				}),

			this.consumeContext(UMB_ACTION_EVENT_CONTEXT, async (context) => {
				this.#eventContext = context;
			})
				.asPromise({ preventTimeout: true })
				.catch(() => {
					// If the context is not available, we can assume that the context is not available.
					this.#eventContext = undefined;
				}),
		]);

		this.consumeContext(UMB_NOTIFICATION_CONTEXT, (context) => {
			this.#notificationContext = context;
		});

		this.consumeContext(UMB_VALIDATION_CONTEXT, (context) => {
			this.#validationContext = context;
		});
	}

	getEntityType() {
		return UMB_DOCUMENT_ENTITY_TYPE;
	}

	public async publish() {
		throw new Error('Method not implemented.');
	}

	/**
	 * Save and publish the document
	 * @param {UmbWorkspaceActionExecutionOptions} [options] - Optional execution options (e.g. `onActionStarting` invoked after the variant-picker modal closes).
	 * @returns {Promise<void>}
	 * @memberof UmbDocumentPublishingWorkspaceContext
	 */
	public async saveAndPublish(options?: UmbWorkspaceActionExecutionOptions): Promise<void> {
		const elementStyle = (this.getHostElement() as HTMLElement).style;
		elementStyle.removeProperty('--uui-color-invalid');
		elementStyle.removeProperty('--uui-color-invalid-emphasis');
		elementStyle.removeProperty('--uui-color-invalid-standalone');
		elementStyle.removeProperty('--uui-color-invalid-contrast');
		return this.#handleSaveAndPublish(options);
	}

	/**
	 * Schedule the document for publishing
	 * @returns {Promise<void>}
	 * @memberof UmbDocumentPublishingWorkspaceContext
	 */
	public async schedule(): Promise<void> {
		await this.#init;
		if (!this.#documentWorkspaceContext) throw new Error('Document workspace context is missing');

		const unique = this.#documentWorkspaceContext.getUnique();
		if (!unique) throw new Error('Unique is missing');

		const [{ options, selected }, entitiesNeedingAttention, ancestorPublishCoverage] = await Promise.all([
			this.#determineVariantOptions(),
			this.#resolveEntitiesNeedingAttention(),
			this.#getAncestorPublishCoverage(unique),
		]);

		const result = await umbOpenModal(this, UMB_DOCUMENT_SCHEDULE_MODAL, {
			data: {
				options,
				activeVariants: selected,
				currentVariant: this.#getCurrentScheduleVariant(options),
				pickableFilter: this.#publishableVariantsFilter,
				prevalues: options.map((option) => ({
					unique: option.unique,
					schedule: {
						publishTime: option.variant?.scheduledPublishDate,
						unpublishTime: option.variant?.scheduledUnpublishDate,
					},
				})),
				unique,
				itemRepositoryAlias: UMB_DOCUMENT_ITEM_REPOSITORY_ALIAS,
				referenceRepositoryAlias: UMB_DOCUMENT_REFERENCE_REPOSITORY_ALIAS,
				entitiesNeedingAttention,
				ancestorPublishCoverage,
			},
		}).catch(() => undefined);

		if (!result?.selection.length) return;

		// Map to the correct format for the API (UmbDocumentVariantPublishModel)
		const cultureVariants =
			result?.selection.map<UmbDocumentVariantPublishModel>((x) => ({
				variantId: UmbVariantId.FromString(x.unique),
				schedule: {
					publishTime: this.#convertToDateTimeOffset(x.schedule?.publishTime),
					unpublishTime: this.#convertToDateTimeOffset(x.schedule?.unpublishTime),
				},
			})) ?? [];

		if (!cultureVariants.length) return;

		let variantIds = cultureVariants.map((x) => x.variantId);
		variantIds = umbExpandVariantIdsWithSegmentOptions(
			variantIds,
			await this.#documentWorkspaceContext.getVariantOptions(),
		);

		const saveData = await this.#documentWorkspaceContext.constructSaveData(variantIds);
		await this.#documentWorkspaceContext.runMandatoryValidationForSaveData(saveData, variantIds);
		await this.#documentWorkspaceContext.askServerToValidate(saveData, variantIds);

		return this.#documentWorkspaceContext.validateVariantsAndSubmit(
			variantIds,
			async () => {
				try {
					await this.#performSchedule(variantIds, cultureVariants, saveData);
				} catch (error) {
					// Notify only on the publish path. The validation-failure path below already
					// notifies, so a shared top-level .catch would fire a second toast. [JOV]
					this.#notificationContext?.peek('danger', {
						data: { message: this.#localize.term('speechBubbles_editContentScheduledNotSavedText') },
					});
					return Promise.reject(error);
				}
			},
			async (reason?: any) => {
				const notificationContext = await this.getContext(UMB_NOTIFICATION_CONTEXT);
				if (!notificationContext) {
					throw new Error('Notification context is missing');
				}
				notificationContext.peek('danger', {
					data: { message: this.#localize.term('speechBubbles_editContentScheduledNotSavedText') },
				});

				return Promise.reject(reason);
			},
		);
	}

	async #performSchedule(
		variantIds: Array<UmbVariantId>,
		variants: Array<UmbDocumentVariantPublishModel>,
		saveData: UmbDocumentDetailModel,
	): Promise<void> {
		if (!this.#documentWorkspaceContext) {
			throw new Error('Document workspace context is missing');
		}

		const unique = this.#documentWorkspaceContext.getUnique();
		if (!unique) throw new Error('Unique is missing');

		const entityType = this.#documentWorkspaceContext.getEntityType();
		if (!entityType) throw new Error('Entity type is missing');

		// Save the document before scheduling
		await this.#documentWorkspaceContext.performCreateOrUpdate(variantIds, saveData);

		// Schedule the document
		const { error } = await this.#publishingRepository.publish(unique, variants);
		if (error) {
			throw error;
		}

		const notification = {
			data: { message: this.#localize.term('speechBubbles_editContentScheduledSavedText') },
		};
		this.#notificationContext?.peek('positive', notification);

		// reload the document so all states are updated after the publish operation
		// TODO: It seems wrong to make a full reload, In this case I think we can just update the variants status? [NL]
		await this.#documentWorkspaceContext.reload();
		this.#loadAndProcessLastPublished();
		this.referenceCount.clear();

		// request reload of this entity
		const structureEvent = new UmbRequestReloadStructureForEntityEvent({ entityType, unique });
		this.#eventContext?.dispatchEvent(structureEvent);
	}

	/**
	 * Convert a date string to a server time string in ISO format, example: 2021-01-01T12:00:00.000+00:00.
	 * The input must be a valid date string, otherwise it will return null.
	 * The output matches the DateTimeOffset format in C#.
	 * @param {string | null | undefined} dateString - The date string to convert.
	 * @returns {string | null} The ISO date string, or null if invalid.
	 */
	#convertToDateTimeOffset(dateString: string | null | undefined) {
		if (!dateString || dateString.length === 0) {
			return null;
		}

		const date = new Date(dateString);

		if (isNaN(date.getTime())) {
			console.warn(`[Schedule]: Invalid date: ${dateString}`);
			return null;
		}

		// Convert the date to UTC time in ISO format before sending it to the server
		return date.toISOString();
	}

	/**
	 * Save the document and publish it with descendants
	 * @returns {Promise<void>}
	 * @memberof UmbDocumentPublishingWorkspaceContext
	 */
	public async publishWithDescendants(): Promise<void> {
		await this.#init;
		if (!this.#documentWorkspaceContext) throw new Error('Document workspace context is missing');

		const unique = this.#documentWorkspaceContext.getUnique();
		if (!unique) throw new Error('Unique is missing');

		const entityType = this.#documentWorkspaceContext.getEntityType();
		if (!entityType) throw new Error('Entity type is missing');

		const { options, selected } = await this.#determineVariantOptions();

		const result = await umbOpenModal(this, UMB_DOCUMENT_PUBLISH_WITH_DESCENDANTS_MODAL, {
			data: {
				options,
				pickableFilter: this.#publishableVariantsFilter,
			},
			value: { selection: selected },
		}).catch(() => undefined);

		if (!result?.selection.length) return;

		// Map to variantIds
		let variantIds = result?.selection.map((x) => UmbVariantId.FromString(x)) ?? [];

		if (!variantIds.length) return;

		const workspaceContext = this.#documentWorkspaceContext;

		variantIds = umbExpandVariantIdsWithSegmentOptions(variantIds, await workspaceContext.getVariantOptions());
		const saveData = await workspaceContext.constructSaveData(variantIds);

		try {
			await workspaceContext.runMandatoryValidationForSaveData(saveData, variantIds);
		} catch (error) {
			// This throws before the submit flow starts, so nothing downstream tells the user why. [JOV]
			this.#notify('danger', 'speechBubbles_editContentPublishedFailedByValidation');
			throw error;
		}

		await workspaceContext.askServerToValidate(saveData, variantIds);

		return workspaceContext.validateVariantsAndSubmit(
			variantIds,
			() =>
				this.#performPublishWithDescendants({
					workspaceContext,
					unique,
					entityType,
					variantIds,
					saveData,
					includeUnpublishedDescendants: result.includeUnpublishedDescendants ?? false,
				}),
			(reason?: unknown) => this.#saveWithoutPublishing(variantIds, saveData, reason),
		);
	}

	async #performPublishWithDescendants(args: UmbDocumentPublishWithDescendantsArgs): Promise<void> {
		const { workspaceContext, unique, entityType, variantIds } = args;
		const primaryVariantName = workspaceContext.getName(variantIds[0]) ?? '';

		const waitNotice = this.#notificationContext?.peek('warning', {
			data: {
				headline: this.#localize.term('publish_publishAll', primaryVariantName),
				message: this.#localize.term('publish_inProgress'),
			},
		});

		let readBackFailed: boolean;
		try {
			// Each failure path notifies at the point it happens, so that a publish failure after a
			// successful save does not claim the document was not saved. (#14925 review)
			readBackFailed = await this.#saveAndPublishDescendants(args);
		} finally {
			waitNotice?.close();
		}

		this.#notify('positive', 'publish_nodePublishAll', primaryVariantName);
		if (readBackFailed) {
			this.#notify('warning', 'speechBubbles_editContentPublishedReloadFailed');
		}

		await this.#loadAndProcessLastPublished();
		// The save above already dispatched the structure-reload event; the descendants need the children one.
		this.#eventContext?.dispatchEvent(new UmbRequestReloadChildrenOfEntityEvent({ entityType, unique }));
	}

	/**
	 * Peeks a single-message notification, when a notification context is available.
	 * @param {UmbNotificationColor} color - The notification color/severity.
	 * @param {string} messageKey - The localization key for the message.
	 * @param {...string} args - Arguments to interpolate into the localized message.
	 */
	#notify(color: UmbNotificationColor, messageKey: string, ...args: Array<string>): void {
		this.#notificationContext?.peek(color, { data: { message: this.#localize.term(messageKey, ...args) } });
	}

	/**
	 * Saves the selected variants, then publishes them with their descendants. The two are separate
	 * server calls, so the save goes through the default persistence path first: it merges the response
	 * into those variants only and dispatches the save events, leaving the workspace correctly saved
	 * even when the publish leg fails afterwards.
	 * @param {UmbDocumentPublishWithDescendantsArgs} args - The publish arguments.
	 * @returns {Promise<boolean>} whether reading the document back after publishing failed
	 */
	async #saveAndPublishDescendants(args: UmbDocumentPublishWithDescendantsArgs): Promise<boolean> {
		const { workspaceContext, unique, variantIds, saveData, includeUnpublishedDescendants } = args;

		try {
			await workspaceContext.performCreateOrUpdate(variantIds, saveData);
		} catch (error) {
			this.#notify('danger', 'speechBubbles_editContentPublishedFailed');
			throw error;
		}

		const { error } = await this.#publishingRepository.publishWithDescendants(
			unique,
			variantIds,
			includeUnpublishedDescendants,
		);
		if (error) {
			// The document is saved at this point, so do not tell the user that it is not.
			this.#notify('danger', 'speechBubbles_editContentPublishedFailedByValidation');
			throw new Error('Error publishing document with descendants', { cause: error });
		}

		// Publishing changed the variant states, so read them back the same variant-scoped way rather
		// than through reload(), which would replace edits in variants that were not published.
		try {
			await workspaceContext.performCreateOrUpdate(variantIds, saveData, {
				update: () => workspaceContext.loadWithoutPersist(),
			});
			return false;
		} catch {
			return true;
		}
	}

	/**
	 * Save the selected variants without publishing them, for when validation rejects the publish.
	 * Rejects even though the save succeeded, to symbolize that we did not publish. [NL]
	 * @param {Array<UmbVariantId>} variantIds - The variants to save.
	 * @param {UmbDocumentDetailModel} saveData - The data to save.
	 * @param {unknown} reason - The reason the publish was rejected, rethrown after saving.
	 */
	async #saveWithoutPublishing(
		variantIds: Array<UmbVariantId>,
		saveData: UmbDocumentDetailModel,
		reason?: unknown,
	): Promise<void> {
		if (!this.#documentWorkspaceContext) throw new Error('Document workspace context is missing');

		await this.#documentWorkspaceContext.performCreateOrUpdate(variantIds, saveData);
		// TODO: Get rid of the save notification.
		this.#notify('danger', 'speechBubbles_editContentPublishedFailedByValidation');
		throw reason;
	}

	/**
	 * Unpublish the document, asking to discard any unsaved changes first
	 * @returns {Promise<void>}
	 * @memberof UmbDocumentPublishingWorkspaceContext
	 */
	public async unpublish(): Promise<void> {
		await this.#init;
		if (!this.#documentWorkspaceContext) throw new Error('Document workspace context is missing');

		const unique = this.#documentWorkspaceContext.getUnique();
		if (!unique) throw new Error('Unique is missing');

		const entityType = this.#documentWorkspaceContext.getEntityType();
		if (!entityType) throw new Error('Entity type is missing');

		// Unpublishing reloads the workspace, which discards any unsaved edit, so let the user confirm that.
		if (!(await this.#confirmDiscardingUnsavedChanges())) return;

		const action = new UmbContentUnpublishEntityAction(this, {
			unique,
			entityType,
			meta: UmbDocumentUnpublishManifestEntityActionMeta,
		});
		const didUnpublish = await action.executeWithResult();
		if (!didUnpublish) return;

		// Reload workspace data to reflect the unpublished state
		// TODO: It seems wrong to make a full reload, In this case I think we can just update the variants status? [NL]
		await this.#documentWorkspaceContext.reload();
		await this.#loadAndProcessLastPublished();
		this.referenceCount.clear();
	}

	/**
	 * Asks whether to discard unsaved changes, for actions that replace the workspace data.
	 * @returns {Promise<boolean>} false when the user chose to keep their changes
	 */
	async #confirmDiscardingUnsavedChanges(): Promise<boolean> {
		if (!this.#documentWorkspaceContext?.getHasUnpersistedChanges()) return true;

		return umbOpenModal(this, UMB_DISCARD_CHANGES_MODAL).then(
			() => true,
			() => false,
		);
	}

	async #handleSaveAndPublish(executionOptions?: UmbWorkspaceActionExecutionOptions) {
		await this.#init;
		if (!this.#documentWorkspaceContext) throw new Error('Document workspace context is missing');

		const unique = this.#documentWorkspaceContext.getUnique();
		if (!unique) throw new Error('Unique is missing');

		let variantIds: Array<UmbVariantId> = [];

		const { options, selected } = await this.#determineVariantOptions();

		if (options.length === 0) {
			throw new Error('No variants are available');
		}

		// Skip the confirmation dialog only when it would have nothing to say: a single variant to publish,
		// nothing referencing this document, and no referenced element left unpublished. Otherwise open it —
		// the modal hides the variant picker for an invariant document, showing just the reference sections.
		const entitiesNeedingAttention = await this.#resolveEntitiesNeedingAttention();
		const needsModal = await this.#needsPublishConfirmationModal(options, entitiesNeedingAttention);

		if (!needsModal) {
			variantIds.push(UmbVariantId.Create(options[0]));
		} else {
			// Otherwise the modal lets the user pick which variants to publish, and shows the ones that may not be.
			const result = await umbOpenModal(this, UMB_CONTENT_PUBLISH_MODAL, {
				data: {
					headline: this.#localize.term('content_saveAndPublishModalTitle'),
					options,
					// The shared modal's pickableFilter is typed against the generic UmbEntityVariantOptionModel, but
					// #determineVariantOptions() (which supplies `options` above) only ever returns document variants here.
					pickableFilter: (option) => this.#publishableVariantsFilter(option as UmbDocumentVariantOptionModel),
					unique,
					itemRepositoryAlias: UMB_DOCUMENT_ITEM_REPOSITORY_ALIAS,
					referenceRepositoryAlias: UMB_DOCUMENT_REFERENCE_REPOSITORY_ALIAS,
					entitiesNeedingAttention,
				},
				value: { selection: selected },
			}).catch(() => undefined);

			if (!result?.selection.length || !unique) return;

			variantIds = result?.selection.map((x) => UmbVariantId.FromString(x)) ?? [];
		}

		// User has committed to publishing (modal closed with a selection, or no modal needed).
		notifyWorkspaceActionStarting(executionOptions);

		if (this.#documentWorkspaceContext.getVariesBySegment()) {
			variantIds = umbExpandVariantIdsWithSegmentOptions(
				variantIds,
				await this.#documentWorkspaceContext.getVariantOptions(),
			);
		}

		const saveData = await this.#documentWorkspaceContext.constructSaveData(variantIds);
		await this.#documentWorkspaceContext.runMandatoryValidationForSaveData(saveData, variantIds);
		await this.#documentWorkspaceContext.askServerToValidate(saveData, variantIds);

		return this.#documentWorkspaceContext.validateVariantsAndSubmit(
			variantIds,
			() => {
				// Notify only on the publish path. The validation-failure path below already
				// notifies, so a shared top-level .catch would fire a second, contradictory toast. [JOV]
				return this.#performSaveAndPublish(variantIds, saveData).catch(async (error) => {
					const invalidProperties = this.#getInvalidProperties(error?.cause);
					if (invalidProperties.length > 0) {
						await this.#reportInvalidProperties(invalidProperties, variantIds);
					} else if (!apiErrorWasNotified(error?.cause)) {
						// When the server reported why, the user has already seen it. Repeating a generic failure here
						// would contradict it - and mislead, as a rejected publish still leaves the save in effect.
						this.#notify('danger', 'speechBubbles_editContentPublishedFailed');
					}
					return Promise.reject(error);
				});
			},
			(reason?: unknown) => this.#saveWithoutPublishing(variantIds, saveData, reason),
		);
	}

	#getInvalidProperties(error: unknown): Array<string> {
		if (!UmbApiError.isUmbApiError(error)) return [];
		const problemDetails = error.problemDetails;
		if (
			!problemDetails ||
			!('invalidProperties' in problemDetails) ||
			!Array.isArray(problemDetails.invalidProperties)
		) {
			return [];
		}
		return [
			...new Set(
				problemDetails.invalidProperties.filter(
					(alias): alias is string => typeof alias === 'string' && alias.length > 0,
				),
			),
		];
	}

	async #reportInvalidProperties(invalidProperties: Array<string>, variantIds: Array<UmbVariantId>): Promise<void> {
		if (!this.#documentWorkspaceContext) return;

		const docVariesByCulture = this.#documentWorkspaceContext.getVariesByCulture() ?? false;
		const docVariesBySegment = this.#documentWorkspaceContext.getVariesBySegment() ?? false;
		const propertyNames: Array<string> = [];

		for (const alias of invalidProperties) {
			const property = await this.#documentWorkspaceContext.structure.getPropertyStructureByAlias(alias);
			propertyNames.push(property?.name ? this.#localize.string(property.name) : alias);

			const variesByCulture = docVariesByCulture && (property?.variesByCulture ?? false);
			const variesBySegment = docVariesBySegment && (property?.variesBySegment ?? false);

			const targetVariants =
				variesByCulture || variesBySegment
					? variantIds.map(
							(variantId) =>
								new UmbVariantId(
									variesByCulture ? variantId.culture : null,
									variesBySegment ? variantId.segment : null,
								),
						)
					: [UmbVariantId.CreateInvariant()];

			for (const targetVariant of targetVariants) {
				const path = `$.values[${UmbDataPathPropertyValueQuery({
					alias,
					culture: targetVariant.culture,
					segment: targetVariant.segment,
				})}].value`;
				this.#validationContext?.messages.addMessage('server', path, '#validation_invalidValue');
			}
		}

		const primaryVariantName = this.#documentWorkspaceContext.getName(variantIds[0]) ?? '';
		this.#notify('danger', 'publish_contentPublishedFailedInvalid', primaryVariantName, propertyNames.join(', '));
	}

	/**
	 * Whether the publish confirmation modal has anything to say: either there is more than one variant to choose
	 * between (or the only one can't be published), something references this document, or this document references an entity that needs attention.
	 * @param {Array<UmbDocumentVariantOptionModel>} options - The variant options being published.
	 * @param {Array<UmbEntityModel>} entitiesNeedingAttention - Entities this document references that need attention before publishing.
	 * @returns {Promise<boolean>} Whether the confirmation modal should be shown.
	 */
	async #needsPublishConfirmationModal(
		options: Array<UmbDocumentVariantOptionModel>,
		entitiesNeedingAttention: Array<UmbEntityModel>,
	): Promise<boolean> {
		if (options.length > 1 || !this.#publishableVariantsFilter(options[0])) return true;
		// Resolved from draft values, so it applies to a never-saved document too — unlike referencedBy below.
		if (entitiesNeedingAttention.length > 0) return true;
		// A document that has never been saved has no server-side references in either direction yet.
		if (this.#documentWorkspaceContext?.getIsNew()) return false;
		try {
			return (await this.referenceCount.getTotalAsync()) > 0;
		} catch {
			// Couldn't determine the reference count — show the modal rather than risk publishing silently past
			// references we failed to check for.
			return true;
		}
	}

	/**
	 * Resolves the entities this document's current draft directly references that need attention before publishing.
	 * @returns {Promise<Array<UmbEntityModel>>} The referenced entities needing attention.
	 */
	async #resolveEntitiesNeedingAttention(): Promise<Array<UmbEntityModel>> {
		const values = this.#documentWorkspaceContext?.getData()?.values ?? [];
		if (!values.length) return [];
		return this.#referencedEntities.getEntitiesNeedingAttention(values);
	}

	async #performSaveAndPublish(variantIds: Array<UmbVariantId>, saveData: UmbDocumentDetailModel): Promise<void> {
		await this.#init;
		if (!this.#documentWorkspaceContext) throw new Error('Document workspace context is missing');

		const unique = this.#documentWorkspaceContext.getUnique();
		if (!unique) throw new Error('Unique is missing');

		const entityType = this.#documentWorkspaceContext.getEntityType();
		if (!entityType) throw new Error('Entity type is missing');

		// The publish already succeeded server-side once we reach the read-back; a failed read-back must not be
		// reported as a publish failure, so we fall back to the submitted data and flag the editor as stale.
		let reloadAfterPublishFailed = false;
		const loadAfterPublish = async (): Promise<UmbDocumentDetailModel> => {
			try {
				return await this.#documentWorkspaceContext!.loadWithoutPersist();
			} catch {
				reloadAfterPublishFailed = true;
				return { ...saveData, unique: this.#documentWorkspaceContext!.getUnique() ?? saveData.unique };
			}
		};

		await this.#documentWorkspaceContext.performCreateOrUpdate(variantIds, saveData, {
			create: async (data, ids, parent) => {
				const { data: createdUnique, error } = await this.#publishingRepository.createAndPublish(
					data,
					ids,
					parent.unique,
				);
				if (error) throw new Error('Error creating and publishing document', { cause: error });

				// The server may have assigned a different unique than the one this workspace scaffolded with
				// (e.g. a Saving notification handler assigning its own key). The reload below reads by the
				// workspace's current unique, so it must be updated to the actual persisted one first.
				if (createdUnique) {
					this.#documentWorkspaceContext!.setUnique(createdUnique);
				}

				return loadAfterPublish();
			},
			update: async (data, ids) => {
				const { error } = await this.#publishingRepository.updateAndPublish(data, ids);
				if (error) throw new Error('Error updating and publishing document', { cause: error });
				return loadAfterPublish();
			},
		});

		this.#notificationContext?.peek('positive', {
			data: {
				message: this.#localize.term('speechBubbles_editContentPublishedHeader'),
			},
		});

		if (reloadAfterPublishFailed) {
			this.#notificationContext?.peek('warning', {
				data: {
					message: this.#localize.term('speechBubbles_editContentPublishedReloadFailed'),
				},
			});
		}

		await this.#loadAndProcessLastPublished();
		this.referenceCount.clear();

		// Re-read the unique: for a new document, the server may have assigned a different one than the
		// workspace scaffolded with, and `performCreateOrUpdate` above will have re-synced it if so.
		const persistedUnique = this.#documentWorkspaceContext.getUnique() ?? unique;
		const event = new UmbRequestReloadStructureForEntityEvent({ unique: persistedUnique, entityType });
		this.#eventContext?.dispatchEvent(event);
	}

	async #getAncestorPublishCoverage(unique: string): Promise<UmbDocumentAncestorPublishCoverageModel | undefined> {
		const { data, error } = await this.#publishingRepository.ancestorVariantStates(unique);
		if (error || !data) return undefined;
		return computeAncestorPublishCoverage(data);
	}

	#publishableVariantsFilter = (option: UmbDocumentVariantOptionModel) => {
		return this.#documentWorkspaceContext!.getIsWritableVariant(UmbVariantId.Create(option));
	};

	async #determineVariantOptions(): Promise<{
		options: UmbDocumentVariantOptionModel[];
		selected: string[];
	}> {
		await this.#init;
		if (!this.#documentWorkspaceContext) throw new Error('Document workspace context is missing');

		const allOptions = await this.#documentWorkspaceContext.getVariantOptions();
		const options = allOptions.filter((option) => option.segment === null);

		// TODO: this is a temporary copy of the content-detail workspace context method.
		// we need to implement custom selection that makes sense for each the publishing modal.
		let selected = this.#getPublishVariantsSelection();

		// Selected can contain entries that are not part of the options, therefor the modal filters selection based on options.
		selected = selected.filter((x) => options.some((o) => o.unique === x));

		// Filter out variants that cannot be written
		// TODO: This would not work with segments, as the 'selected'-array is an array of strings, not UmbVariantId's. [NL]
		// Please have a look at the implementation in the content-detail workspace context, as that one compares variantIds. [NL]
		selected = selected.filter((x) => this.#documentWorkspaceContext!.getIsWritableVariant(new UmbVariantId(x)));

		return {
			options,
			selected,
		};
	}

	#getCurrentScheduleVariant(options: Array<UmbDocumentVariantOptionModel>): string | undefined {
		if (!this.#documentWorkspaceContext) throw new Error('Document workspace context is missing');
		// The schedule dialog lists cultures only, so an active segment variant resolves to its culture.
		const activeCultures = this.#documentWorkspaceContext.splitView
			.getActiveVariants()
			.map((x) => UmbVariantId.Create(x).toSegmentInvariant().toString());

		return activeCultures.find((unique) => {
			const option = options.find((o) => o.unique === unique);
			return !!option && this.#publishableVariantsFilter(option);
		});
	}

	#getPublishVariantsSelection() {
		if (!this.#documentWorkspaceContext) throw new Error('Document workspace context is missing');
		const activeVariants = this.#documentWorkspaceContext.splitView.getActiveVariants();
		const activeVariantIds = activeVariants.map((x) => UmbVariantId.Create(x));
		const changedVariantIds = this.#documentWorkspaceContext.getChangedVariants();
		const activeAndChangedVariantIds = [...activeVariantIds, ...changedVariantIds];

		// if a segment has been changed, we select the "parent" culture variant as it is currently only possible to select between cultures in the dialogs
		const changedParentCultureVariantIds = activeAndChangedVariantIds
			.filter((x) => x.segment !== null)
			.map((x) => x.toSegmentInvariant());

		const selected = [...activeAndChangedVariantIds, ...changedParentCultureVariantIds].map((variantId) =>
			variantId.toString(),
		);

		const uniqueSelected = [...new Set(selected)];

		return uniqueSelected;
	}

	async #initPendingChanges() {
		if (!this.#documentWorkspaceContext) {
			// Do not complain in this case.
			return;
		}
		this.observe(
			observeMultiple([this.#documentWorkspaceContext.unique, this.#documentWorkspaceContext.isNew]),
			([unique, isNew]) => {
				// We have loaded in a new document, so we need to clear the states
				if (unique !== this.#currentUnique) {
					this.#clear();
				}

				this.#currentUnique = unique;
				this.referenceCount.setUnique(unique ?? undefined).catch(() => undefined);

				if (isNew === false && unique) {
					this.#loadAndProcessLastPublished().catch(() => undefined);
				}
			},
			'uniqueObserver',
		);

		this.observe(
			this.#documentWorkspaceContext.persistedData,
			() => {
				// The unique/isNew observer fires before document data is loaded,
				// so #loadAndProcessLastPublished may return early (no variants yet).
				// When persistedData arrives and published data hasn't been loaded,
				// trigger the load now that variant data is available.
				if (!this.#publishedDocumentData && this.#hasPublishedVariant()) {
					this.#loadAndProcessLastPublished().catch(() => undefined);
				} else {
					this.#processPendingChanges();
				}
			},
			'umbPersistedDataObserver',
		);

		this.observe(
			this.#documentWorkspaceContext.variesByCulture,
			(variesByCulture) => {
				const previousVariesByCulture = this.#variesByCulture;
				this.#variesByCulture = variesByCulture;
				if (
					previousVariesByCulture === undefined ||
					variesByCulture === undefined ||
					previousVariesByCulture === variesByCulture
				) {
					return;
				}
				// The server migrates the published version when the content type's variance changes,
				// so the cached copy no longer compares correctly against the persisted data:
				this.#publishedDocumentData = undefined;
				this.#loadAndProcessLastPublished().catch(() => undefined);
			},
			'umbVariesByCultureObserver',
		);
	}

	#hasPublishedVariant() {
		// Use persisted data (falls back to current) because this may be called
		// from the persistedData observer before setCurrent has run.
		const variants =
			this.#documentWorkspaceContext?.getPersistedData()?.variants ?? this.#documentWorkspaceContext?.getVariants();
		return (
			variants?.some(
				(variant) =>
					variant.state === UmbDocumentVariantState.PUBLISHED ||
					variant.state === UmbDocumentVariantState.PUBLISHED_PENDING_CHANGES,
			) ?? false
		);
	}

	async #loadAndProcessLastPublished() {
		if (!this.#documentWorkspaceContext) throw new Error('Document workspace context is missing');

		// No need to check pending changes for new documents
		if (this.#documentWorkspaceContext.getIsNew()) return;

		const unique = this.#documentWorkspaceContext.getUnique();
		if (!unique) throw new Error('Unique is missing');

		// Only load the published data if the document is already published or has been published before
		const hasPublishedVariant = this.#hasPublishedVariant();
		if (!hasPublishedVariant) return;

		// Prevent concurrent loads (e.g. save-and-publish calls #clear then reload,
		// which can trigger this from both the persistedData observer and explicitly).
		if (this.#loadingPublishedData) return;
		this.#loadingPublishedData = true;

		try {
			const { data } = await this.#publishingRepository.published(unique);
			this.#publishedDocumentData = data;
			this.#processPendingChanges();
		} finally {
			this.#loadingPublishedData = false;
		}
	}

	#processPendingChanges() {
		if (!this.#documentWorkspaceContext) throw new Error('Document workspace context is missing');

		const persistedData = this.#documentWorkspaceContext.getPersistedData();
		const publishedData = this.#publishedDocumentData;
		if (!persistedData || !publishedData) return;

		this.publishedPendingChanges.process({ persistedData, publishedData });
	}

	#clear() {
		this.#publishedDocumentData = undefined;
		this.#loadingPublishedData = false;
		this.publishedPendingChanges.clear();
	}
}

export { UmbDocumentPublishingWorkspaceContext as api };
