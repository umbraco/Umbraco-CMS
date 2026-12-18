import { UMB_ELEMENT_WORKSPACE_CONTEXT } from '../../workspace/element-workspace.context-token.js';
import type { UmbElementDetailModel, UmbElementVariantOptionModel } from '../../types.js';
import { UmbElementVariantState } from '../../variant-state.js';
import { UMB_ELEMENT_ITEM_REPOSITORY_ALIAS, UMB_ELEMENT_REFERENCE_REPOSITORY_ALIAS } from '../../constants.js';
import { UmbElementPublishingRepository } from '../repository/index.js';
import { UmbElementPublishedPendingChangesManager } from '../pending-changes/index.js';
import type { UmbElementVariantPublishModel } from '../types.js';
import { UmbElementUnpublishManifestEntityActionMeta } from '../unpublish/entity-action/constants.js';
import { UMB_ELEMENT_SCHEDULE_MODAL } from '../schedule-publish/constants.js';
import { UMB_ELEMENT_ENTITY_TYPE } from '../../entity.js';
import { UMB_ELEMENT_WORKSPACE_ALIAS } from '../../workspace/constants.js';
import { UMB_ELEMENT_PUBLISHING_WORKSPACE_CONTEXT } from './element-publishing.workspace-context.token.js';
import { UMB_ELEMENT_PUBLISHING_SHORTCUT_UNIQUE } from './constants.js';
import { umbNeedsPublishConfirmation } from './needs-publish-confirmation.function.js';
import { observeMultiple } from '@umbraco-cms/backoffice/observable-api';
import { umbOpenModal } from '@umbraco-cms/backoffice/modal';
import {
	UMB_CONTENT_PUBLISH_MODAL,
	UmbContentReferencedEntitiesManager,
	UmbContentUnpublishEntityAction,
} from '@umbraco-cms/backoffice/content';
import { UmbEntityReferenceCountManager } from '@umbraco-cms/backoffice/relations';
import { UmbContextBase } from '@umbraco-cms/backoffice/class-api';
import { UmbLocalizationController } from '@umbraco-cms/backoffice/localization-api';
import { UmbRequestReloadStructureForEntityEvent } from '@umbraco-cms/backoffice/entity-action';
import { UmbVariantId, umbExpandVariantIdsWithSegmentOptions } from '@umbraco-cms/backoffice/variant';
import { UMB_ACTION_EVENT_CONTEXT } from '@umbraco-cms/backoffice/action';
import { apiErrorWasNotified } from '@umbraco-cms/backoffice/resources';
import { UMB_NOTIFICATION_CONTEXT } from '@umbraco-cms/backoffice/notification';
import { notifyWorkspaceActionStarting } from '@umbraco-cms/backoffice/workspace';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbEntityModel, UmbEntityUnique } from '@umbraco-cms/backoffice/entity';
import type {
	UmbPublishableWorkspaceContext,
	UmbWorkspaceActionExecutionOptions,
} from '@umbraco-cms/backoffice/workspace';

export class UmbElementPublishingWorkspaceContext extends UmbContextBase implements UmbPublishableWorkspaceContext {
	/**
	 * Manages the pending changes for the published element.
	 * @memberof UmbElementPublishingWorkspaceContext
	 */
	public readonly publishedPendingChanges = new UmbElementPublishedPendingChangesManager(this);

	/**
	 * Tracks how many items reference this element, so the publish flow can decide whether the confirmation
	 * dialog has anything to say for a single-variant element (it always has something to say once there are
	 * multiple variants to choose between). Loaded lazily, at the point of publishing/scheduling, rather than
	 * on workspace load.
	 * @memberof UmbElementPublishingWorkspaceContext
	 */
	public readonly referenceCount = new UmbEntityReferenceCountManager(this, {
		referenceRepositoryAlias: UMB_ELEMENT_REFERENCE_REPOSITORY_ALIAS,
		prefetch: false,
	});

	/**
	 * Resolves the elements this element directly references (via its draft property values) that are not
	 * fully published, for the same publish-confirmation decision as {@link referenceCount}.
	 * @memberof UmbElementPublishingWorkspaceContext
	 */
	readonly #referencedEntities = new UmbContentReferencedEntitiesManager(this);

	#init: Promise<unknown>;
	#elementWorkspaceContext?: typeof UMB_ELEMENT_WORKSPACE_CONTEXT.TYPE;
	#eventContext?: typeof UMB_ACTION_EVENT_CONTEXT.TYPE;
	#publishingRepository = new UmbElementPublishingRepository(this);
	#publishedElementData?: UmbElementDetailModel;
	#loadingPublishedData = false;
	#currentUnique?: UmbEntityUnique;
	#notificationContext?: typeof UMB_NOTIFICATION_CONTEXT.TYPE;
	readonly #localize = new UmbLocalizationController(this);

	workspaceAlias = UMB_ELEMENT_WORKSPACE_ALIAS;

	constructor(host: UmbControllerHost) {
		super(host, UMB_ELEMENT_PUBLISHING_WORKSPACE_CONTEXT);

		this.#init = Promise.all([
			this.consumeContext(UMB_ELEMENT_WORKSPACE_CONTEXT, async (context) => {
				if (this.#elementWorkspaceContext) {
					// remove shortcut:
					this.#elementWorkspaceContext.view.shortcuts.removeOne(UMB_ELEMENT_PUBLISHING_SHORTCUT_UNIQUE);
				}
				this.#elementWorkspaceContext = context;
				this.#elementWorkspaceContext?.view.shortcuts.addOne({
					unique: UMB_ELEMENT_PUBLISHING_SHORTCUT_UNIQUE,
					label: '#buttons_saveAndPublish',
					key: 'p',
					modifier: true,
					action: () => this.saveAndPublish(),
				});
				this.#initPendingChanges();
			})
				.asPromise({ preventTimeout: true })
				.catch(() => {
					this.#elementWorkspaceContext = undefined;
				}),

			this.consumeContext(UMB_ACTION_EVENT_CONTEXT, async (context) => {
				this.#eventContext = context;
			})
				.asPromise({ preventTimeout: true })
				.catch(() => {
					this.#eventContext = undefined;
				}),
		]);

		this.consumeContext(UMB_NOTIFICATION_CONTEXT, (context) => {
			this.#notificationContext = context;
		});
	}

	getEntityType() {
		return UMB_ELEMENT_ENTITY_TYPE;
	}

	public async publish() {
		throw new Error('Method not implemented. Use saveAndPublish() instead.');
	}

	/**
	 * Save and publish the element
	 * @param {UmbWorkspaceActionExecutionOptions} [options] - Optional execution options (e.g. `onActionStarting` invoked after the variant-picker modal closes).
	 * @returns {Promise<void>}
	 * @memberof UmbElementPublishingWorkspaceContext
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
	 * Unpublish the element
	 * @returns {Promise<void>}
	 * @memberof UmbElementPublishingWorkspaceContext
	 */
	public async unpublish(): Promise<void> {
		await this.#init;
		if (!this.#elementWorkspaceContext) throw new Error('Element workspace context is missing');

		const unique = this.#elementWorkspaceContext.getUnique();
		if (!unique) throw new Error('Unique is missing');

		const entityType = this.#elementWorkspaceContext.getEntityType();
		if (!entityType) throw new Error('Entity type is missing');

		const action = new UmbContentUnpublishEntityAction(this, {
			unique,
			entityType,
			meta: UmbElementUnpublishManifestEntityActionMeta,
		});
		const didUnpublish = await action.executeWithResult();
		if (!didUnpublish) return;

		// Reload workspace data to reflect the unpublished state
		await this.#elementWorkspaceContext.reload();
		await this.#loadAndProcessLastPublished();
		this.referenceCount.clear();
	}

	/**
	 * Schedule the element for publishing
	 * @returns {Promise<void>}
	 * @memberof UmbElementPublishingWorkspaceContext
	 */
	public async schedule(): Promise<void> {
		await this.#init;
		if (!this.#elementWorkspaceContext) throw new Error('Element workspace context is missing');

		const unique = this.#elementWorkspaceContext.getUnique();
		if (!unique) throw new Error('Unique is missing');

		const entityType = this.#elementWorkspaceContext.getEntityType();
		if (!entityType) throw new Error('Entity type is missing');

		const { options, selected } = await this.#determineVariantOptions();
		const entitiesNeedingAttention = await this.#resolveEntitiesNeedingAttention();

		const result = await umbOpenModal(this, UMB_ELEMENT_SCHEDULE_MODAL, {
			data: {
				options,
				activeVariants: selected,
				pickableFilter: this.#publishableVariantsFilter,
				prevalues: options.map((option) => ({
					unique: option.unique,
					schedule: {
						publishTime: option.variant?.scheduledPublishDate,
						unpublishTime: option.variant?.scheduledUnpublishDate,
					},
				})),
				unique,
				itemRepositoryAlias: UMB_ELEMENT_ITEM_REPOSITORY_ALIAS,
				referenceRepositoryAlias: UMB_ELEMENT_REFERENCE_REPOSITORY_ALIAS,
				entitiesNeedingAttention,
			},
		}).catch(() => undefined);

		if (!result?.selection.length) return;

		// Map to the correct format for the API (UmbElementVariantPublishModel)
		const variants =
			result?.selection.map<UmbElementVariantPublishModel>((x) => ({
				variantId: UmbVariantId.FromString(x.unique),
				schedule: {
					publishTime: this.#convertToDateTimeOffset(x.schedule?.publishTime),
					unpublishTime: this.#convertToDateTimeOffset(x.schedule?.unpublishTime),
				},
			})) ?? [];

		if (!variants.length) return;

		let variantIds = variants.map((x) => x.variantId);

		if (this.#elementWorkspaceContext.getVariesBySegment()) {
			variantIds = umbExpandVariantIdsWithSegmentOptions(
				variantIds,
				await this.#elementWorkspaceContext.getVariantOptions(),
			);
		}

		const saveData = await this.#elementWorkspaceContext.constructSaveData(variantIds);
		await this.#elementWorkspaceContext.runMandatoryValidationForSaveData(saveData, variantIds);
		await this.#elementWorkspaceContext.askServerToValidate(saveData, variantIds);

		return this.#elementWorkspaceContext.validateVariantsAndSubmit(
			variantIds,
			async () => {
				try {
					if (!this.#elementWorkspaceContext) {
						throw new Error('Element workspace context is missing');
					}

					// Save the element before scheduling
					await this.#elementWorkspaceContext.performCreateOrUpdate(variantIds, saveData);

					// Schedule the element
					const { error } = await this.#publishingRepository.publish(unique, variants);
					if (error) {
						throw error;
					}

					const notification = {
						data: { message: this.#localize.term('speechBubbles_editContentScheduledSavedText') },
					};
					this.#notificationContext?.peek('positive', notification);

					// reload the element so all states are updated after the schedule operation
					await this.#elementWorkspaceContext.reload();
					this.referenceCount.clear();

					// request reload of this entity
					const structureEvent = new UmbRequestReloadStructureForEntityEvent({ entityType, unique });
					this.#eventContext?.dispatchEvent(structureEvent);
				} catch (error) {
					// Notify only on the publish path. The validation-failure path below already
					// notifies, so a shared top-level .catch would fire a second toast.
					this.#notificationContext?.peek('danger', {
						data: { message: this.#localize.term('speechBubbles_editContentScheduledNotSavedText') },
					});

					return Promise.reject(error);
				}
			},
			async (reason?: unknown) => {
				this.#notificationContext?.peek('danger', {
					data: { message: this.#localize.term('speechBubbles_editContentScheduledNotSavedText') },
				});

				return Promise.reject(reason);
			},
		);
	}

	/**
	 * Convert a date string to a server time string in ISO format, example: 2021-01-01T12:00:00.000+00:00.
	 * The input must be a valid date string, otherwise it will return null.
	 * The output matches the DateTimeOffset format in C#.
	 * @param dateString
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

	async #handleSaveAndPublish(executionOptions?: UmbWorkspaceActionExecutionOptions) {
		await this.#init;
		if (!this.#elementWorkspaceContext) throw new Error('Element workspace context is missing');

		const unique = this.#elementWorkspaceContext.getUnique();
		if (!unique) throw new Error('Unique is missing');

		let variantIds: Array<UmbVariantId> = [];

		const { options, selected } = await this.#determineVariantOptions();

		if (options.length === 0) {
			throw new Error('No variants are available');
		}

		// Skip the confirmation dialog only when it would have nothing to say: a single variant that may be published,
		// no items referencing this element, and no referenced element left unpublished. Otherwise open it — the modal
		// lets the user pick which variants to publish, shows the ones that may not be, and (for a single option) just
		// the reference sections.
		const entitiesNeedingAttention = await this.#resolveEntitiesNeedingAttention();
		const needsModal =
			!this.#publishableVariantsFilter(options[0]) ||
			(await umbNeedsPublishConfirmation(
				options.length,
				() => this.#getReferenceCount(),
				entitiesNeedingAttention.length,
			));

		if (!needsModal) {
			variantIds.push(UmbVariantId.Create(options[0]));
		} else {
			const result = await umbOpenModal(this, UMB_CONTENT_PUBLISH_MODAL, {
				data: {
					headline: this.#localize.term('content_saveAndPublishModalTitle'),
					description: '#elements_confirmPublishDescription',
					options,
					pickableFilter: (option) => this.#publishableVariantsFilter(option as UmbElementVariantOptionModel),
					unique,
					itemRepositoryAlias: UMB_ELEMENT_ITEM_REPOSITORY_ALIAS,
					referenceRepositoryAlias: UMB_ELEMENT_REFERENCE_REPOSITORY_ALIAS,
					entitiesNeedingAttention,
				},
				value: { selection: selected },
			}).catch(() => undefined);

			if (!result?.selection.length || !unique) return;

			variantIds = result?.selection.map((x) => UmbVariantId.FromString(x)) ?? [];
		}

		// User has committed to publishing (modal closed with a selection, or no modal needed).
		notifyWorkspaceActionStarting(executionOptions);

		if (this.#elementWorkspaceContext.getVariesBySegment()) {
			variantIds = umbExpandVariantIdsWithSegmentOptions(
				variantIds,
				await this.#elementWorkspaceContext.getVariantOptions(),
			);
		}

		const saveData = await this.#elementWorkspaceContext.constructSaveData(variantIds);
		await this.#elementWorkspaceContext.runMandatoryValidationForSaveData(saveData, variantIds);
		await this.#elementWorkspaceContext.askServerToValidate(saveData, variantIds);

		return this.#elementWorkspaceContext.validateVariantsAndSubmit(
			variantIds,
			() => {
				// Notify only on the publish path. The validation-failure path below already
				// notifies, so a shared top-level .catch would fire a second, contradictory toast.
				return this.#performSaveAndPublish(variantIds, saveData).catch((error) => {
					// When the server reported why, the user has already seen it. Repeating a generic failure here
					// would contradict it - and mislead, as a rejected publish still leaves the save in effect.
					if (!apiErrorWasNotified(error?.cause)) {
						this.#notificationContext?.peek('danger', {
							data: { message: this.#localize.term('speechBubbles_editElementPublishedFailed') },
						});
					}
					return Promise.reject(error);
				});
			},
			async (reason?: unknown) => {
				// If data of the selection is not valid Then just save:
				await this.#elementWorkspaceContext!.performCreateOrUpdate(variantIds, saveData);
				// Notifying that the save was successful, but we did not publish
				this.#notificationContext?.peek('danger', {
					data: { message: this.#localize.term('speechBubbles_editContentPublishedFailedByValidation') },
				});
				return await Promise.reject(reason);
			},
		);
	}

	/**
	 * The number of items referencing this element. A never-saved element has no server-side references yet.
	 * @returns {Promise<number>} The reference count.
	 */
	async #getReferenceCount(): Promise<number> {
		if (this.#elementWorkspaceContext?.getIsNew()) return 0;
		return this.referenceCount.getTotalAsync();
	}

	/**
	 * Resolves the entities this element's current draft directly references that need attention before publishing.
	 * @returns {Promise<Array<UmbEntityModel>>} The referenced entities needing attention.
	 */
	async #resolveEntitiesNeedingAttention(): Promise<Array<UmbEntityModel>> {
		const values = this.#elementWorkspaceContext?.getData()?.values ?? [];
		if (!values.length) return [];
		return this.#referencedEntities.getEntitiesNeedingAttention(values);
	}

	async #performSaveAndPublish(variantIds: Array<UmbVariantId>, saveData: UmbElementDetailModel): Promise<void> {
		await this.#init;
		if (!this.#elementWorkspaceContext) throw new Error('Element workspace context is missing');

		const unique = this.#elementWorkspaceContext.getUnique();
		if (!unique) throw new Error('Unique is missing');

		const entityType = this.#elementWorkspaceContext.getEntityType();
		if (!entityType) throw new Error('Entity type is missing');

		// The publish already succeeded server-side once we reach the read-back; a failed read-back must not be
		// reported as a publish failure, so we fall back to the submitted data and flag the editor as stale.
		let reloadAfterPublishFailed = false;
		const loadAfterPublish = async (): Promise<UmbElementDetailModel> => {
			try {
				return await this.#elementWorkspaceContext!.loadWithoutPersist();
			} catch {
				reloadAfterPublishFailed = true;
				return { ...saveData, unique: this.#elementWorkspaceContext!.getUnique() ?? saveData.unique };
			}
		};

		await this.#elementWorkspaceContext.performCreateOrUpdate(variantIds, saveData, {
			create: async (data, ids, parent) => {
				const { data: createdUnique, error } = await this.#publishingRepository.createAndPublish(
					data,
					ids,
					parent.unique,
				);
				if (error) throw new Error('Error creating and publishing element', { cause: error });

				// The server may have assigned a different unique than the one this workspace scaffolded with
				// (e.g. a Saving notification handler assigning its own key). The reload below reads by the
				// workspace's current unique, so it must be updated to the actual persisted one first.
				if (createdUnique) {
					this.#elementWorkspaceContext!.setUnique(createdUnique);
				}

				return loadAfterPublish();
			},
			update: async (data, ids) => {
				const { error } = await this.#publishingRepository.updateAndPublish(data, ids);
				if (error) throw new Error('Error updating and publishing element', { cause: error });
				return loadAfterPublish();
			},
		});

		this.#notificationContext?.peek('positive', {
			data: {
				message: this.#localize.term('speechBubbles_editElementPublishedHeader'),
			},
		});

		if (reloadAfterPublishFailed) {
			this.#notificationContext?.peek('warning', {
				data: {
					message: this.#localize.term('speechBubbles_editElementPublishedReloadFailed'),
				},
			});
		}

		await this.#loadAndProcessLastPublished();
		this.referenceCount.clear();

		const event = new UmbRequestReloadStructureForEntityEvent({ unique, entityType });
		this.#eventContext?.dispatchEvent(event);
	}

	#publishableVariantsFilter = (option: UmbElementVariantOptionModel) => {
		return this.#elementWorkspaceContext!.getIsWritableVariant(UmbVariantId.Create(option));
	};

	async #determineVariantOptions(): Promise<{
		options: UmbElementVariantOptionModel[];
		selected: string[];
	}> {
		await this.#init;
		if (!this.#elementWorkspaceContext) throw new Error('Element workspace context is missing');

		const allOptions = await this.#elementWorkspaceContext.getVariantOptions();
		const options = allOptions.filter((option) => option.segment === null);

		let selected = this.#getPublishVariantsSelection();

		// Selected can contain entries that are not part of the options, therefor filter based on options.
		selected = selected.filter((x) => options.some((o) => o.unique === x));

		// Filter out variants that cannot be written
		selected = selected.filter((x) => this.#elementWorkspaceContext!.getIsWritableVariant(new UmbVariantId(x)));

		return {
			options,
			selected,
		};
	}

	#getPublishVariantsSelection() {
		if (!this.#elementWorkspaceContext) throw new Error('Element workspace context is missing');
		const activeVariants = this.#elementWorkspaceContext.splitView.getActiveVariants();
		const activeVariantIds = activeVariants.map((x) => UmbVariantId.Create(x));
		const changedVariantIds = this.#elementWorkspaceContext.getChangedVariants();
		const activeAndChangedVariantIds = [...activeVariantIds, ...changedVariantIds];

		// if a segment has been changed, we select the "parent" culture variant
		const changedParentCultureVariantIds = activeAndChangedVariantIds
			.filter((x) => x.segment !== null)
			.map((x) => x.toSegmentInvariant());

		const selected = [...activeAndChangedVariantIds, ...changedParentCultureVariantIds].map((variantId) =>
			variantId.toString(),
		);

		return [...new Set(selected)];
	}

	async #initPendingChanges() {
		if (!this.#elementWorkspaceContext) {
			return;
		}

		this.observe(
			observeMultiple([this.#elementWorkspaceContext.unique, this.#elementWorkspaceContext.isNew]),
			([unique, isNew]) => {
				// We have loaded in a new element, so we need to clear the states
				if (unique !== this.#currentUnique) {
					this.#clear();
				}

				this.#currentUnique = unique;
				this.referenceCount.setUnique(unique ?? undefined).catch(() => undefined);

				if (isNew === false && unique) {
					this.#loadAndProcessLastPublished();
				}
			},
			'uniqueObserver',
		);

		this.observe(
			this.#elementWorkspaceContext.persistedData,
			() => {
				// The unique observer fires before the variants load, so load the published data once they have.
				if (!this.#publishedElementData && this.#hasPublishedVariant()) {
					this.#loadAndProcessLastPublished().catch(() => undefined);
				} else {
					this.#processPendingChanges();
				}
			},
			'umbPersistedDataObserver',
		);
	}

	#hasPublishedVariant() {
		// Persisted data first: the persistedData observer can run before the current data is set.
		const variants =
			this.#elementWorkspaceContext?.getPersistedData()?.variants ?? this.#elementWorkspaceContext?.getVariants();
		return (
			variants?.some(
				(variant) =>
					variant.state === UmbElementVariantState.PUBLISHED ||
					variant.state === UmbElementVariantState.PUBLISHED_PENDING_CHANGES,
			) ?? false
		);
	}

	async #loadAndProcessLastPublished() {
		if (!this.#elementWorkspaceContext) throw new Error('Element workspace context is missing');

		// No need to check pending changes for new elements
		if (this.#elementWorkspaceContext.getIsNew()) return;

		// getUnique() guards against the window between unique being set and data loading
		// starting (_getDataPromise being set). Fall back to #currentUnique, which is
		// synchronously up-to-date from the unique observable.
		const unique = this.#elementWorkspaceContext.getUnique() ?? this.#currentUnique;
		if (!unique) throw new Error('Unique is missing');

		// Only load the published data if the element is already published or has been published before
		const hasPublishedVariant = this.#hasPublishedVariant();
		if (!hasPublishedVariant) return;

		// Both the persistedData observer and save-and-publish can start a load at the same time.
		if (this.#loadingPublishedData) return;
		this.#loadingPublishedData = true;

		try {
			const { data } = await this.#publishingRepository.published(unique);
			this.#publishedElementData = data;
			this.#processPendingChanges();
		} finally {
			this.#loadingPublishedData = false;
		}
	}

	#processPendingChanges() {
		if (!this.#elementWorkspaceContext) throw new Error('Element workspace context is missing');

		const persistedData = this.#elementWorkspaceContext.getPersistedData();
		const publishedData = this.#publishedElementData;
		if (!persistedData || !publishedData) return;

		this.publishedPendingChanges.process({ persistedData, publishedData });
	}

	#clear() {
		this.#publishedElementData = undefined;
		this.publishedPendingChanges.clear();
	}
}

export { UmbElementPublishingWorkspaceContext as api };
