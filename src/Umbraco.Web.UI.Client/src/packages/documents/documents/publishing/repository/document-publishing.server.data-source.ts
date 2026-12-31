import type { UmbDocumentDetailModel, UmbDocumentVariantPublishModel } from '../../types.js';
import type { UmbAncestorForCoverage } from '../utils.js';
import { UMB_DOCUMENT_ENTITY_TYPE } from '../../entity.js';
import { documentItemCache } from '../../item/repository/document-item.server.cache.js';
import {
	umbMapDocumentCreateRequestBody,
	umbMapDocumentUpdateRequestBody,
} from '../../repository/detail/document-detail-request.mappers.js';
import type {
	CreateAndPublishDocumentRequestModel,
	CultureAndScheduleRequestModel,
	PublishDocumentRequestModel,
	PublishDocumentWithDescendantsRequestModel,
	UnpublishDocumentRequestModel,
	UpdateAndPublishDocumentRequestModel,
} from '@umbraco-cms/backoffice/external/backend-api';
import { DocumentService } from '@umbraco-cms/backoffice/external/backend-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { tryExecute } from '@umbraco-cms/backoffice/resources';
import type { UmbVariantId } from '@umbraco-cms/backoffice/variant';
import type { UmbDataSourceResponse } from '@umbraco-cms/backoffice/repository';

/**
 * A server data source for Document publishing
 * @class UmbDocumentPublishingServerDataSource
 */
export class UmbDocumentPublishingServerDataSource {
	#host: UmbControllerHost;

	/**
	 * Creates an instance of UmbDocumentPublishingServerDataSource.
	 * @param {UmbControllerHost} host - The controller host for this controller to be appended to
	 * @memberof UmbDocumentPublishingServerDataSource
	 */
	constructor(host: UmbControllerHost) {
		this.#host = host;
	}

	/**
	 * Creates and publishes a new Document on the server in a single operation
	 * @param {UmbDocumentDetailModel} model - Document Model
	 * @param {Array<UmbVariantId>} variantIds - The variants to publish after creating
	 * @param {string | null} parentUnique - The unique of the parent to create under
	 * @returns {Promise<UmbDataSourceResponse>} The result of the create and publish request
	 * @memberof UmbDocumentPublishingServerDataSource
	 */
	async createAndPublish(
		model: UmbDocumentDetailModel,
		variantIds: Array<UmbVariantId>,
		parentUnique: string | null = null,
	): Promise<UmbDataSourceResponse<string>> {
		if (!model) throw new Error('Document is missing');
		if (!model.unique) throw new Error('Document unique is missing');

		const body: CreateAndPublishDocumentRequestModel = {
			...umbMapDocumentCreateRequestBody(model, parentUnique),
			culturesToPublish: this.#mapCulturesToPublish(variantIds),
		};

		// 201 Created returns only the key (no document body). The workspace reloads after this to refresh
		// its state, so we deliberately do NOT re-read the full document here — that would be a redundant
		// round-trip on top of the reload.
		const { data, error } = await tryExecute(this.#host, DocumentService.postDocumentCreateAndPublish({ body }));

		if (!error && parentUnique) {
			// The parent's cached item may not yet report that it has children.
			documentItemCache.delete(parentUnique);
		}

		// The generated response type is `unknown` (Swagger has no schema for the empty 201 body), but the
		// Umb-Generated-Resource interceptor rewrites it to the created document's key at runtime.
		return { data: data as string | undefined, error };
	}

	/**
	 * Updates and publishes a Document on the server in a single operation
	 * @param {UmbDocumentDetailModel} model - Document Model
	 * @param {Array<UmbVariantId>} variantIds - The variants to publish after updating
	 * @returns {Promise<UmbDataSourceResponse>} The result of the update and publish request
	 * @memberof UmbDocumentPublishingServerDataSource
	 */
	async updateAndPublish(model: UmbDocumentDetailModel, variantIds: Array<UmbVariantId>) {
		if (!model.unique) throw new Error('Unique is missing');

		const body: UpdateAndPublishDocumentRequestModel = {
			...umbMapDocumentUpdateRequestBody(model),
			culturesToPublish: this.#mapCulturesToPublish(variantIds),
		};

		// 200 returns only a notification header (no document body). The workspace reloads after this to
		// refresh its state, so we deliberately do NOT re-read the full document here.
		return this.#invalidateItemOnSuccess(
			model.unique,
			tryExecute(this.#host, DocumentService.putDocumentByIdUpdateAndPublish({ path: { id: model.unique }, body })),
		);
	}

	/**
	 * Removes the Document from the item cache once a change to it succeeds, as the server event that
	 * invalidates the cached item can arrive after the response.
	 * @template T
	 * @param {string} unique - The unique of the changed Document
	 * @param {Promise<T>} request - The request that changes the Document
	 * @returns {Promise<T>} The result of the request
	 */
	async #invalidateItemOnSuccess<T extends { error?: unknown }>(unique: string, request: Promise<T>): Promise<T> {
		const result = await request;
		if (!result.error) {
			documentItemCache.delete(unique);
		}
		return result;
	}

	/**
	 * Maps the selected variants to the culture codes accepted by the create/update-and-publish endpoints.
	 * Invariant content types require an empty array (cultures cannot be specified), and the server rejects
	 * `null`/`"*"` entries, so invariant variants are filtered out and only distinct culture codes remain.
	 * @param {Array<UmbVariantId>} variantIds - The selected variants to publish
	 * @returns {Array<string>} The distinct culture codes to publish
	 */
	#mapCulturesToPublish(variantIds: Array<UmbVariantId>): Array<string> {
		return [...new Set(variantIds.filter((x) => !x.isCultureInvariant()).map((x) => x.toCultureString()))];
	}

	/**
	 * Publish one or more variants of a Document
	 * @param {string} unique - The unique of the Document
	 * @param {Array<UmbDocumentVariantPublishModel>} variants - The variants to publish
	 * @returns {Promise<UmbDataSourceResponse>} The result of the publish request
	 * @memberof UmbDocumentPublishingServerDataSource
	 */
	async publish(unique: string, variants: Array<UmbDocumentVariantPublishModel>) {
		if (!unique) throw new Error('Id is missing');

		const publishSchedules: CultureAndScheduleRequestModel[] = variants.map<CultureAndScheduleRequestModel>(
			(variant) => {
				return {
					culture: variant.variantId.isCultureInvariant() ? null : variant.variantId.toCultureString(),
					schedule: variant.schedule,
				};
			},
		);

		// TODO: THIS DOES NOT TAKE SEGMENTS INTO ACCOUNT!!!!!!
		const body: PublishDocumentRequestModel = {
			publishSchedules,
		};

		return this.#invalidateItemOnSuccess(
			unique,
			tryExecute(this.#host, DocumentService.putDocumentByIdPublish({ path: { id: unique }, body: body })),
		);
	}

	/**
	 * Unpublish one or more variants of a Document
	 * @param {string} unique - The unique of the Document
	 * @param {Array<UmbVariantId>} variantIds - The variants to unpublish
	 * @returns {Promise<UmbDataSourceResponse>} The result of the unpublish request
	 * @memberof UmbDocumentPublishingServerDataSource
	 */
	async unpublish(unique: string, variantIds: Array<UmbVariantId>) {
		if (!unique) throw new Error('Id is missing');

		// TODO: THIS DOES NOT TAKE SEGMENTS INTO ACCOUNT!!!!!!

		// If variants are culture invariant, we need to pass null to the API
		const hasInvariant = variantIds.some((variant) => variant.isCultureInvariant());

		const body: UnpublishDocumentRequestModel = {
			cultures: hasInvariant ? null : variantIds.map((variant) => variant.toCultureString()),
		};

		return this.#invalidateItemOnSuccess(
			unique,
			tryExecute(this.#host, DocumentService.putDocumentByIdUnpublish({ path: { id: unique }, body: body })),
		);
	}

	/**
	 * Publish variants of a document and all its descendants
	 * @param {string} unique - The unique of the Document
	 * @param {Array<UmbVariantId>} variantIds - The variants to publish
	 * @param {boolean} includeUnpublishedDescendants - Whether to include unpublished descendants
	 * @memberof UmbDocumentPublishingServerDataSource
	 */
	async publishWithDescendants(
		unique: string,
		variantIds: Array<UmbVariantId>,
		includeUnpublishedDescendants: boolean,
	) {
		if (!unique) throw new Error('Id is missing');

		const body: PublishDocumentWithDescendantsRequestModel = {
			cultures: variantIds.map((variant) => variant.toCultureString()),
			includeUnpublishedDescendants,
		};

		// Initiate the publish descendants task and get back a task Id.
		const { data, error } = await tryExecute(
			this.#host,
			DocumentService.putDocumentByIdPublishWithDescendants({ path: { id: unique }, body: body }),
		);

		if (error || !data) {
			return { error };
		}

		const taskId = data.taskId;

		// Poll until we know publishing is finished, then return the result.
		let isFirstPoll = true;
		while (true) {
			await new Promise((resolve) => setTimeout(resolve, isFirstPoll ? 1000 : 5000));
			isFirstPoll = false;
			const { data, error } = await tryExecute(
				this.#host,
				DocumentService.getDocumentByIdPublishWithDescendantsResultByTaskId({ path: { id: unique, taskId } }),
			);
			if (error || !data) {
				return { error };
			}

			if (data.isComplete) {
				// Which descendants changed is not known here, so the whole item cache is cleared.
				documentItemCache.clear();
				return { error: undefined };
			}
		}
	}

	/**
	 * Get the published Document by its unique
	 * @param {string} unique - Document unique
	 * @returns {Promise<UmbDataSourceResponse<UmbDocumentDetailModel>>} Published document
	 * @memberof UmbDocumentPublishingServerDataSource
	 */
	async published(unique: string): Promise<UmbDataSourceResponse<UmbDocumentDetailModel>> {
		if (!unique) throw new Error('Unique is missing');

		const { data, error } = await tryExecute(
			this.#host,
			DocumentService.getDocumentByIdPublished({ path: { id: unique } }),
		);

		if (error || !data) {
			return { error };
		}

		// TODO: make data mapper to prevent errors
		const document: UmbDocumentDetailModel = {
			entityType: UMB_DOCUMENT_ENTITY_TYPE,
			unique: data.id,
			values: data.values.map((value) => {
				return {
					editorAlias: value.editorAlias,
					culture: value.culture || null,
					segment: value.segment || null,
					alias: value.alias,
					value: value.value,
				};
			}),
			variants: data.variants.map((variant) => {
				return {
					culture: variant.culture || null,
					segment: variant.segment || null,
					state: variant.state,
					name: variant.name,
					publishDate: variant.publishDate || null,
					createDate: variant.createDate,
					updateDate: variant.updateDate,
					scheduledPublishDate: variant.scheduledPublishDate || null,
					scheduledUnpublishDate: variant.scheduledUnpublishDate || null,
					flags: variant.flags,
				};
			}),
			template: data.template ? { unique: data.template.id } : null,
			documentType: {
				unique: data.documentType.id,
				collection: data.documentType.collection ? { unique: data.documentType.collection.id } : null,
				icon: data.documentType.icon,
			},
			isTrashed: data.isTrashed,
			flags: data.flags,
		};

		return { data: document };
	}

	/**
	 * Get the variant states of each ancestor of a Document
	 * @param {string} unique - Document unique
	 * @returns {Promise<UmbDataSourceResponse<Array<UmbAncestorForCoverage>>>} The ancestors, with the culture and state of each of their variants
	 * @memberof UmbDocumentPublishingServerDataSource
	 */
	async ancestorVariantStates(unique: string): Promise<UmbDataSourceResponse<Array<UmbAncestorForCoverage>>> {
		if (!unique) throw new Error('Unique is missing');

		const { data, error } = await tryExecute(
			this.#host,
			DocumentService.getItemDocumentAncestors({ query: { id: [unique] } }),
			{ disableNotifications: true },
		);

		if (error || !data) {
			return { error };
		}

		const ancestors = data.find((entry) => entry.id === unique)?.ancestors ?? [];
		return {
			data: ancestors.map((ancestor) => ({
				variants: ancestor.variants.map((variant) => ({
					culture: variant.culture || null,
					state: variant.state,
				})),
			})),
		};
	}
}
