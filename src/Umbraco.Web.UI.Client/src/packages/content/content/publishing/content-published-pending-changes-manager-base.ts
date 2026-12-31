import type { UmbContentDetailModel, UmbElementValueModel } from '../types.js';
import { UmbMergeContentVariantDataController } from '../controller/merge-content-variant-data.controller.js';
import type { UmbPublishedVariantWithPendingChanges } from './types.js';
import { UmbVariantId } from '@umbraco-cms/backoffice/variant';
import { UmbPropertyValueIndex } from '@umbraco-cms/backoffice/property';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { jsonStringComparison, UmbArrayState } from '@umbraco-cms/backoffice/observable-api';
import type { UmbEntityVariantModel } from '@umbraco-cms/backoffice/variant';

export interface UmbContentPublishedPendingChangesManagerProcessArgs<TDetailModel extends UmbContentDetailModel> {
	persistedData: TDetailModel;
	publishedData: TDetailModel;
}

/**
 * Base class for managing pending changes between persisted and published content.
 * @exports
 * @abstract
 * @class UmbContentPublishedPendingChangesManagerBase
 * @augments {UmbControllerBase}
 */
export abstract class UmbContentPublishedPendingChangesManagerBase<
	TDetailModel extends UmbContentDetailModel<TVariantModel>,
	TVariantModel extends UmbEntityVariantModel = UmbEntityVariantModel,
> extends UmbControllerBase {
	#variantsWithChanges = new UmbArrayState<UmbPublishedVariantWithPendingChanges>([], (x) => x.variantId.toString());
	/** Observable emitting the list of variants that have unpublished changes. */
	public readonly variantsWithChanges = this.#variantsWithChanges.asObservable();

	/**
	 * Checks each variant if there are any pending changes to publish.
	 * @param {UmbContentPublishedPendingChangesManagerProcessArgs<TDetailModel>} args - The arguments for the process.
	 * @returns {Promise<void>}
	 */
	async process(args: UmbContentPublishedPendingChangesManagerProcessArgs<TDetailModel>): Promise<void> {
		if (!args.persistedData) throw new Error('Persisted data is missing');
		if (!args.publishedData) throw new Error('Published data is missing');
		if (args.persistedData.unique !== args.publishedData.unique)
			throw new Error('Persisted and published data does not have the same unique');

		const variantIds = args.persistedData.variants?.map((x) => UmbVariantId.CreateFromPartial(x)) ?? [];

		// Values are never mutated during the comparison, so they are shared rather than cloned.
		const publishedData = this.#cloneForComparison(args.publishedData);

		// Every variant merges the same two lists of values, so index each of them once and share it.
		// Notice the published data is the persisted side of each merge, and the persisted data is the draft side.
		const publishedValuesIndex = new UmbPropertyValueIndex(publishedData.values);
		const persistedValuesIndex = new UmbPropertyValueIndex(args.persistedData.values);

		const pendingChangesPromises = variantIds.map((variantId) =>
			this.#processVariant(publishedData, args.persistedData, variantId, publishedValuesIndex, persistedValuesIndex),
		);
		const variantsWithPendingChanges = (await Promise.all(pendingChangesPromises)).filter((x) => x !== null);
		this.#variantsWithChanges.setValue(variantsWithPendingChanges);
	}

	async #processVariant(
		publishedData: TDetailModel,
		persistedData: TDetailModel,
		variantId: UmbVariantId,
		publishedValuesIndex: UmbPropertyValueIndex<UmbElementValueModel>,
		persistedValuesIndex: UmbPropertyValueIndex<UmbElementValueModel>,
	): Promise<UmbPublishedVariantWithPendingChanges | null> {
		const mergeController = new UmbMergeContentVariantDataController(this);
		mergeController.setPersistedValuesIndex(publishedValuesIndex);
		mergeController.setDraftValuesIndex(persistedValuesIndex);

		const mergedData = await mergeController.process(publishedData, persistedData, [variantId], [variantId]);
		const mergedDataClone = this.#cloneForComparison(mergedData);
		const publishedDataClone = { ...publishedData };

		this.cleanDataBeforeComparison(mergedDataClone, publishedDataClone);

		const hasChanges = jsonStringComparison(mergedDataClone, publishedDataClone) === false;
		return hasChanges ? { variantId } : null;
	}

	/**
	 * Gets the variants with changes.
	 * @returns {Array<UmbPublishedVariantWithPendingChanges>} The variants with pending changes.
	 */
	getVariantsWithChanges(): Array<UmbPublishedVariantWithPendingChanges> {
		return this.#variantsWithChanges.getValue();
	}

	/**
	 * Hook to clean data before comparison. Override to remove properties
	 * that should not affect the pending-changes calculation.
	 * Both models are shallow copies that share their `values` with the source data,
	 * so replace top-level properties rather than mutating nested objects.
	 * @template {UmbEntityVariantModel} TVariantModel
	 * @template {UmbContentDetailModel<TVariantModel>} TDetailModel
	 * @param {TDetailModel} _mergedData - The merged data clone.
	 * @param {TDetailModel} _publishedData - The published data clone.
	 */

	protected cleanDataBeforeComparison(_mergedData: TDetailModel, _publishedData: TDetailModel): void {
		// No-op by default. Subclasses can override.
	}

	#cloneForComparison(data: TDetailModel): TDetailModel {
		return { ...data, variants: data.variants.map(this.#cleanVariantForComparison) };
	}

	#cleanVariantForComparison = (variant: TVariantModel): TVariantModel => {
		const clone = { ...variant };
		// The server seems to have some date mismatches when quickly
		// fetching content after a save and comparing it to the published version.
		// This is a temporary workaround to not include these dates in the comparison.
		// eslint-disable-next-line @typescript-eslint/ban-ts-comment
		// @ts-expect-error
		delete clone.updateDate;
		return clone;
	};

	/**
	 * Clear all states/values.
	 */
	clear() {
		this.#variantsWithChanges.setValue([]);
	}
}
