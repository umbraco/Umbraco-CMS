import { UmbDocumentTypeDetailRepository } from '../../../document-types/repository/detail/document-type-detail.repository.js';
import { UmbDocumentPropertyDatasetContext } from '../../property-dataset-context/document-property-dataset.context.js';
import type { UmbDocumentDetailRepository } from '../../repository/index.js';
import { UMB_DOCUMENT_DETAIL_REPOSITORY_ALIAS, UmbDocumentSegmentRepository } from '../../repository/index.js';
import type { UmbDocumentDetailModel, UmbDocumentVariantModel } from '../../types.js';
import {
	UMB_CREATE_DOCUMENT_WORKSPACE_PATH_PATTERN,
	UMB_CREATE_FROM_BLUEPRINT_DOCUMENT_WORKSPACE_PATH_PATTERN,
	UMB_DOCUMENT_COLLECTION_ALIAS,
	UMB_DOCUMENT_ENTITY_TYPE,
	UMB_DOCUMENT_RECYCLE_BIN_ROOT_WORKSPACE_PATH,
	UMB_DOCUMENT_SAVE_MODAL,
	UMB_DOCUMENT_USER_PERMISSION_CONDITION_ALIAS,
	UMB_EDIT_DOCUMENT_WORKSPACE_PATH_PATTERN,
	UMB_USER_PERMISSION_DOCUMENT_CREATE,
	UMB_USER_PERMISSION_DOCUMENT_UPDATE,
} from '../../constants.js';
import { UmbDocumentValidationRepository } from '../../repository/validation/index.js';
import { UMB_DOCUMENT_CONFIGURATION_CONTEXT } from '../../index.js';
import { UMB_DOCUMENTS_SECTION_PATH } from '../../../section/paths.js';
import { UMB_DOCUMENT_DETAIL_MODEL_VARIANT_SCAFFOLD, UMB_DOCUMENT_WORKSPACE_ALIAS } from '../constants.js';
import { createExtensionApiByAlias } from '@umbraco-cms/backoffice/extension-registry';
import type { UmbApi } from '@umbraco-cms/backoffice/extension-api';
import { UmbContentDetailWorkspaceContextBase } from '@umbraco-cms/backoffice/content';
import { UmbDeprecation } from '@umbraco-cms/backoffice/utils';
import { UmbDocumentBlueprintDetailRepository } from '@umbraco-cms/backoffice/document-blueprint';
import { UmbEntityContentTypeEntityContext } from '@umbraco-cms/backoffice/content-type';
import { UmbPreviewController } from '@umbraco-cms/backoffice/preview';
import { UmbVariantId } from '@umbraco-cms/backoffice/variant';
import { UmbLocalizationController } from '@umbraco-cms/backoffice/localization-api';
import { UMB_NOTIFICATION_CONTEXT } from '@umbraco-cms/backoffice/notification';
import {
	UmbWorkspaceIsNewRedirectController,
	UmbWorkspaceIsNewRedirectControllerAlias,
} from '@umbraco-cms/backoffice/workspace';
import { UMB_DOCUMENT_TYPE_ENTITY_TYPE } from '@umbraco-cms/backoffice/document-type';
import type { UmbWorkspaceActionExecutionOptions } from '@umbraco-cms/backoffice/workspace';
import type { UmbContentWorkspaceContext } from '@umbraco-cms/backoffice/content';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbDocumentTypeDetailModel } from '@umbraco-cms/backoffice/document-type';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';
import type { UmbEntityVariantOptionModel } from '@umbraco-cms/backoffice/variant';

type ContentModel = UmbDocumentDetailModel;
type ContentTypeModel = UmbDocumentTypeDetailModel;
export class UmbDocumentWorkspaceContext
	extends UmbContentDetailWorkspaceContextBase<
		ContentModel,
		UmbDocumentDetailRepository,
		ContentTypeModel,
		UmbDocumentVariantModel
	>
	implements UmbContentWorkspaceContext<ContentModel, ContentTypeModel, UmbDocumentVariantModel>
{
	readonly isTrashed = this._data.createObservablePartOfCurrent((data) => data?.isTrashed);

	readonly contentTypeUnique = this._data.createObservablePartOfCurrent((data) => data?.documentType.unique);

	/*
	 * @deprecated Use `collection.hasCollection` instead, will be removed in v.18
	 */
	readonly contentTypeHasCollection = this._data.createObservablePartOfCurrent(
		(data) => !!data?.documentType.collection,
	);

	readonly contentTypeIcon = this._data.createObservablePartOfCurrent((data) => data?.documentType.icon || null);

	readonly templateId = this._data.createObservablePartOfCurrent((data) => data?.template?.unique || null);

	#entityContentTypeContext = new UmbEntityContentTypeEntityContext(this);
	#documentSegmentRepository = new UmbDocumentSegmentRepository(this);
	#previewController = new UmbPreviewController(this);
	#localize = new UmbLocalizationController(this);

	constructor(host: UmbControllerHost) {
		super(host, {
			entityType: UMB_DOCUMENT_ENTITY_TYPE,
			workspaceAlias: UMB_DOCUMENT_WORKSPACE_ALIAS,
			collectionAlias: UMB_DOCUMENT_COLLECTION_ALIAS,
			detailRepositoryAlias: UMB_DOCUMENT_DETAIL_REPOSITORY_ALIAS,
			contentTypeDetailRepository: UmbDocumentTypeDetailRepository,
			contentValidationRepository: UmbDocumentValidationRepository,
			skipValidationOnSubmit: false,
			ignoreValidationResultOnSubmit: true,
			contentVariantScaffold: UMB_DOCUMENT_DETAIL_MODEL_VARIANT_SCAFFOLD,
			contentTypePropertyName: 'documentType',
			saveModalToken: UMB_DOCUMENT_SAVE_MODAL,
		});

		this.consumeContext(UMB_DOCUMENT_CONFIGURATION_CONTEXT, async (context) => {
			const config = await context?.getDocumentConfiguration();
			const allowSegmentCreation = config?.allowNonExistingSegmentsCreation ?? false;

			// Deprecation warning for allowNonExistingSegmentsCreation (default from server is true, so we warn on false)
			if (!allowSegmentCreation) {
				new UmbDeprecation({
					deprecated: 'The "AllowNonExistingSegmentsCreation" setting is deprecated.',
					removeInVersion: '19.0.0',
					solution: 'This functionality will be moved to a client-side extension.',
				}).warn();
			}

			this._variantOptionsFilter = (variantOption) => {
				const isNotCreatedSegmentVariant = variantOption.segment && !variantOption.variant;

				// Do not allow creating a segment variant
				if (!allowSegmentCreation && isNotCreatedSegmentVariant) {
					return false;
				}

				return true;
			};
		});

		this.observe(
			this.contentTypeUnique,
			(unique) => {
				this.#entityContentTypeContext.setEntityType(unique ? UMB_DOCUMENT_TYPE_ENTITY_TYPE : undefined);
				this.#entityContentTypeContext.setUnique(unique ?? undefined);
				if (unique) {
					this.structure.loadType(unique);
				}
			},
			null,
		);

		this.observe(
			this.isNew,
			(isNew) => {
				if (isNew === undefined) return;
				if (isNew) {
					this.#enforceUserPermission(
						UMB_USER_PERMISSION_DOCUMENT_CREATE,
						'You do not have permission to create documents.',
					);
				} else {
					this.#enforceUserPermission(
						UMB_USER_PERMISSION_DOCUMENT_UPDATE,
						'You do not have permission to update documents.',
					);
				}
			},
			null,
		);

		this.routes.setRoutes([
			{
				path: UMB_CREATE_FROM_BLUEPRINT_DOCUMENT_WORKSPACE_PATH_PATTERN.toString(),
				component: () => import('../document-workspace-editor.element.js'),
				setup: async (_component, info) => {
					const parentEntityType = info.match.params.parentEntityType;
					const parentUnique: string | null =
						info.match.params.parentUnique === 'null' ? null : info.match.params.parentUnique;
					const documentTypeUnique = info.match.params.documentTypeUnique;
					const blueprintUnique = info.match.params.blueprintUnique;

					await this.create(
						{ entityType: parentEntityType, unique: parentUnique },
						documentTypeUnique,
						blueprintUnique,
					);

					new UmbWorkspaceIsNewRedirectController(
						this,
						this,
						this.getHostElement().shadowRoot!.querySelector('umb-router-slot')!,
					);
				},
			},
			{
				path: UMB_CREATE_DOCUMENT_WORKSPACE_PATH_PATTERN.toString(),
				component: () => import('../document-workspace-editor.element.js'),
				setup: async (_component, info) => {
					const parentEntityType = info.match.params.parentEntityType;
					const parentUnique = info.match.params.parentUnique === 'null' ? null : info.match.params.parentUnique;
					const documentTypeUnique = info.match.params.documentTypeUnique;
					await this.create({ entityType: parentEntityType, unique: parentUnique }, documentTypeUnique);
					new UmbWorkspaceIsNewRedirectController(
						this,
						this,
						this.getHostElement().shadowRoot!.querySelector('umb-router-slot')!,
					);
				},
			},
			{
				path: UMB_EDIT_DOCUMENT_WORKSPACE_PATH_PATTERN.toString(),
				component: () => import('../document-workspace-editor.element.js'),
				setup: async (_component, info) => {
					this.removeUmbControllerByAlias(UmbWorkspaceIsNewRedirectControllerAlias);
					const unique = info.match.params.unique;
					await this.load(unique);
				},
			},
		]);
	}

	protected override _getNavigationParentItemPath(entity: UmbEntityModel | undefined): string | undefined {
		if (!entity?.unique) {
			return this._data.getCurrent()?.isTrashed
				? UMB_DOCUMENT_RECYCLE_BIN_ROOT_WORKSPACE_PATH
				: UMB_DOCUMENTS_SECTION_PATH;
		}
		return UMB_EDIT_DOCUMENT_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
	}

	#enforcedVerbs = new Map<string, Promise<UmbApi>>();

	#enforceUserPermission(verb: string, message: string) {
		if (this.#enforcedVerbs.has(verb)) return;

		// We set the initial permission state to false because the condition is false by default and only execute the callback if it changes.
		this.#handleUserPermissionChange(verb, false, message);

		const condition = createExtensionApiByAlias(this, UMB_DOCUMENT_USER_PERMISSION_CONDITION_ALIAS, [
			{
				config: {
					allOf: [verb],
				},
				onChange: (permitted: boolean) => {
					this.#handleUserPermissionChange(verb, permitted, message);
				},
			},
		]);
		this.#enforcedVerbs.set(verb, condition);
	}

	override resetState() {
		this.#enforcedVerbs.forEach((condition) => condition.then((api) => api.destroy()).catch(() => undefined));
		this.#enforcedVerbs.clear();
		super.resetState();
	}

	protected override async _loadSegmentsFor(unique: string): Promise<void> {
		if (!unique) {
			this._segments.setValue([]);
			return;
		}
		const { data } = await this.#documentSegmentRepository.getDocumentByIdSegmentOptions(unique, {
			skip: 0,
			take: 9999,
		});
		this._segments.setValue(data?.items ?? []);
	}

	async create(parent: UmbEntityModel, documentTypeUnique: string, blueprintUnique?: string) {
		if (blueprintUnique) {
			this.resetState();
			this.loading.addState({ unique: 'blueprint-fetch' });

			const blueprintRepository = new UmbDocumentBlueprintDetailRepository(this);
			const { data } = await blueprintRepository.scaffoldByUnique(blueprintUnique);

			if (!data) {
				this.loading.removeState('blueprint-fetch');
				throw new Error('Blueprint data is missing');
			}

			this.loading.removeState('blueprint-fetch');
			return this.createScaffold({
				parent,
				preset: {
					documentType: data.documentType,
					values: data.values,
					variants: data.variants as Array<UmbDocumentVariantModel>,
				},
			});
		}

		return this.createScaffold({
			parent,
			preset: {
				documentType: {
					unique: documentTypeUnique,
				},
			},
		});
	}

	/**
	 * @deprecated will be removed in v.18
	 * @returns {string} The collection alias.
	 */
	getCollectionAlias() {
		return UMB_DOCUMENT_COLLECTION_ALIAS;
	}

	/**
	 * Gets the unique identifier of the content type.
	 * @deprecated Use `getContentTypeUnique` instead.
	 * @returns { string | undefined} The unique identifier of the content type.
	 * @memberof UmbDocumentWorkspaceContext
	 */
	getContentTypeId(): string | undefined {
		return this.getContentTypeUnique();
	}

	/**
	 * Gets the unique identifier of the content type.
	 * @returns { string | undefined} The unique identifier of the content type.
	 * @memberof UmbDocumentWorkspaceContext
	 */
	getContentTypeUnique(): string | undefined {
		return this.getData()?.documentType.unique;
	}

	/**
	 * Set the template
	 * @param {string | null} templateUnique The unique identifier of the template, or null to clear the template.
	 * @memberof UmbDocumentWorkspaceContext
	 */
	setTemplate(templateUnique: string | null) {
		this._data.updateCurrent({ template: templateUnique ? { unique: templateUnique } : null });
	}

	protected override async _handleSave(executionOptions?: UmbWorkspaceActionExecutionOptions) {
		const elementStyle = (this.getHostElement() as HTMLElement).style;
		elementStyle.setProperty('--uui-color-invalid', 'var(--uui-color-warning)');
		elementStyle.setProperty('--uui-color-invalid-emphasis', 'var(--uui-color-warning-emphasis)');
		elementStyle.setProperty('--uui-color-invalid-standalone', 'var(--uui-color-warning-standalone)');
		elementStyle.setProperty('--uui-color-invalid-contrast', 'var(--uui-color-warning-contrast)');
		await super._handleSave(executionOptions);
	}

	public async saveAndPreview(urlProviderAlias?: string): Promise<void> {
		return await this.#handleSaveAndPreview(urlProviderAlias ?? 'umbDocumentUrlProvider');
	}

	async #handleSaveAndPreview(urlProviderAlias: string) {
		if (!urlProviderAlias) throw new Error('Url provider alias is missing');

		const unique = this.getUnique();
		if (!unique) throw new Error('Unique is missing');

		const activeVariant = this.splitView.getActiveVariants()[0];
		const previewVariantId = activeVariant ? UmbVariantId.Create(activeVariant) : UmbVariantId.CreateInvariant();

		// Saves the variants the Save dialog would preselect, without asking, so preview stays a single click.
		const { options, selected } = await this._determineVariantOptions();
		if (selected.length > 0) {
			const variantIds = selected.map((variantId) => UmbVariantId.FromString(variantId));
			const saveData = await this.constructSaveData(variantIds);

			// Run mandatory validation (checks for name, etc.)
			await this.runMandatoryValidationForSaveData(saveData, variantIds);

			// Ask server to validate and show validation tooltips (like the Save action does)
			await this.askServerToValidate(saveData, variantIds);

			// Perform save
			await this.performCreateOrUpdate(variantIds, saveData);

			if (this.getVariesByCulture()) {
				await this.#notifySavedVariants(options, variantIds);
			}
		}

		await this.#previewController.preview({
			unique,
			urlProviderAlias,
			culture: previewVariantId.culture,
			segment: previewVariantId.segment,
		});
	}

	async #notifySavedVariants(
		options: Array<UmbEntityVariantOptionModel<UmbDocumentVariantModel>>,
		variantIds: Array<UmbVariantId>,
	) {
		const cultures = [
			...new Set(variantIds.map((variantId) => variantId.culture).filter((culture) => culture !== null)),
		];
		if (cultures.length === 0) return;

		const names = cultures.map(
			(culture) =>
				options.find((option) => option.culture === culture && option.segment === null)?.language.name ?? culture,
		);

		const notificationContext = await this.getContext(UMB_NOTIFICATION_CONTEXT);
		notificationContext?.peek('positive', {
			data: {
				headline: this.#localize.term('speechBubbles_editContentSavedHeader'),
				message: this.#localize.term('speechBubbles_editVariantSavedText', this.#localize.list(names)),
			},
		});
	}

	public createPropertyDatasetContext(
		host: UmbControllerHost,
		variantId: UmbVariantId,
	): UmbDocumentPropertyDatasetContext {
		return new UmbDocumentPropertyDatasetContext(host, this, variantId);
	}

	async #handleUserPermissionChange(identifier: string, permitted: boolean, message: string) {
		if (permitted) {
			this.readOnlyGuard?.removeRule(identifier);
			return;
		}

		this.readOnlyGuard?.addRule({
			unique: identifier,
			message,
			/* This guard is a bit backwards. The rule is permitted to be read-only.
			If the user does not have permission, we set it to true = permitted to be read-only. */
			permitted: true,
		});
	}
}

export default UmbDocumentWorkspaceContext;
