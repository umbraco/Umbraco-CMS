import type { UmbContentLikeDetailModel, UmbPotentialContentValueModel } from '../types.js';
import { _sortContentValuesByVariant } from '../utils/sort-content-values-by-variant.function.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { createExtensionApi } from '@umbraco-cms/backoffice/extension-api';
import { UmbExtensionsManifestCache } from '@umbraco-cms/backoffice/extension-registry';
import { UmbPropertyValueIndex, type ManifestPropertyValueResolver } from '@umbraco-cms/backoffice/property';
import {
	umbVariantIdsToCultures,
	umbVariantObjectSortCompare,
	type UmbEntityVariantModel,
	type UmbVariantDataModel,
	type UmbVariantId,
} from '@umbraco-cms/backoffice/variant';

/**
 * @function defaultCompareVariantMethod
 * @param {UmbEntityVariantModel} a - the first variant to compare.
 * @param {UmbEntityVariantModel} b - the second variant to compare.
 * @returns {boolean} - true if the two models are equally unique.
 */
function defaultCompareVariantMethod(a: UmbEntityVariantModel, b: UmbEntityVariantModel) {
	return a.culture === b.culture;
}

/**
 * @function defaultCompareVariantDataMethod
 * @param {UmbVariantDataModel} a - the first variant to compare.
 * @param {UmbVariantDataModel} b - the second variant to compare.
 * @returns {boolean} - true if the two models are equally unique.
 */
function defaultCompareVariantDataMethod(a: UmbVariantDataModel, b: UmbVariantDataModel) {
	return a.culture === b.culture;
}

// Equal exactly when the default compare methods above consider two variants equal.
const variantCultureKey = (variant: { culture: string | null }) => `${variant.culture}`;

/**
 * Finds the first variant in `list[0..end)` that `compare` matches with `variant`.
 * @param {Array<T>} list - The variants to search.
 * @param {T} variant - The variant to match.
 * @param {(a: T, b: T) => boolean} compare - Called with the list entry first and `variant` second.
 * @param {number} end - The index to stop before.
 * @returns {number} The index of the match, or -1 when there is none.
 */
function indexOfMatch<T>(list: Array<T>, variant: T, compare: (a: T, b: T) => boolean, end: number): number {
	for (let i = 0; i < end; i++) {
		if (compare(list[i], variant)) return i;
	}
	return -1;
}

export class UmbMergeContentVariantDataController extends UmbControllerBase {
	#resolvers = new UmbExtensionsManifestCache<ManifestPropertyValueResolver>(
		this,
		'propertyValueResolver',
		(manifest, editorAlias) => manifest.forEditorAlias === editorAlias,
	);
	#persistedValuesIndex?: UmbPropertyValueIndex<UmbPotentialContentValueModel>;
	#draftValuesIndex?: UmbPropertyValueIndex<UmbPotentialContentValueModel>;

	/**
	 * Supplies a prebuilt index over the persisted `values` passed to {@link process}, so it does not have to build its own.
	 * Useful when several controllers merge against the same persisted data. The index must have been built from exactly
	 * those values; no check is made. It applies to the top-level values only, not to values nested inside property values.
	 * @param {UmbPropertyValueIndex<UmbPotentialContentValueModel>} index - An index over the persisted `values`.
	 */
	setPersistedValuesIndex(index: UmbPropertyValueIndex<UmbPotentialContentValueModel>): void {
		this.#persistedValuesIndex = index;
	}

	/**
	 * Supplies a prebuilt index over the draft (current) `values` passed to {@link process}, so it does not have to build its own.
	 * Useful when several controllers merge the same draft data. The index must have been built from exactly
	 * those values; no check is made. It applies to the top-level values only, not to values nested inside property values.
	 * @param {UmbPropertyValueIndex<UmbPotentialContentValueModel>} index - An index over the draft `values`.
	 */
	setDraftValuesIndex(index: UmbPropertyValueIndex<UmbPotentialContentValueModel>): void {
		this.#draftValuesIndex = index;
	}

	/**
	 * Merges content variant data based on selected variants and variants to process.
	 * @param {UmbContentLikeDetailModel | undefined} persistedData - The persisted content variant data.
	 * @param {UmbContentLikeDetailModel} currentData - The current content variant data.
	 * @param {Array<UmbVariantId>} selectedVariants - The selected variants.
	 * @param {Array<UmbVariantId>} variantsToProcess - The variants to process. Value-entries are matched on culture only, so a process culture includes all of its segment values, whichever segment the given variant carries. We sometimes have additional variants that we like to process. This is typically the invariant variant, which we do not want to have as part of the variants data therefore a difference.
	 * @returns {Promise<UmbContentLikeDetailModel>} - A promise that resolves to the merged content variant data.
	 */
	async process<ModelType extends UmbContentLikeDetailModel>(
		persistedData: ModelType | undefined,
		currentData: ModelType,
		selectedVariants: Array<UmbVariantId>,
		variantsToProcess: Array<UmbVariantId>,
	): Promise<ModelType> {
		// Combine data and persisted data depending on the selectedVariants. Always use the invariant values from the data.
		// loops over each entry in values, determine wether the value should be from the data or the persisted data, depending on wether its a selectedVariant or an invariant value.
		// loops over each entry in variants, determine wether the variant should be from the data or the persisted data, depending on the selectedVariants.
		const result = { ...currentData };
		result.values = await this.#processValues<ModelType['values'][0]>(
			persistedData?.values,
			currentData.values,
			variantsToProcess,
			this.#persistedValuesIndex,
			this.#draftValuesIndex,
		);

		if (currentData.variants) {
			// Notice for variants we do not want to include all the variants that we are processing. but just the once selected for the process. (Not include invariant if we are in a variant document) [NL]
			result.variants = this.#processVariants(
				persistedData?.variants,
				currentData.variants,
				selectedVariants,
				defaultCompareVariantMethod,
				variantCultureKey,
			).sort(umbVariantObjectSortCompare);
		}

		this.destroy();

		return result;
	}

	/**
	 * Builds and saves values based on selected variants and variants to process.
	 * @param {Array<UmbPotentialContentValueModel> | undefined} persistedValues - The persisted values.
	 * @param {Array<UmbPotentialContentValueModel> | undefined} draftValues - The draft values.
	 * @param {Array<UmbVariantId>} variantsToProcess - The variants to process.
	 * @param {UmbPropertyValueIndex<UmbPotentialContentValueModel>} [suppliedPersistedIndex] - A prebuilt index over `persistedValues`, built here when omitted.
	 * @param {UmbPropertyValueIndex<UmbPotentialContentValueModel>} [suppliedDraftIndex] - A prebuilt index over `draftValues`, built here when omitted.
	 * @returns {Promise<Array<UmbPotentialContentValueModel>>} - A promise that resolves to the processed values.
	 */
	async #processValues<T extends UmbPotentialContentValueModel = UmbPotentialContentValueModel>(
		persistedValues: Array<T> | undefined,
		draftValues: Array<T> | undefined,
		variantsToProcess: Array<UmbVariantId>,
		suppliedPersistedIndex?: UmbPropertyValueIndex<UmbPotentialContentValueModel>,
		suppliedDraftIndex?: UmbPropertyValueIndex<UmbPotentialContentValueModel>,
	): Promise<Array<T>> {
		const persistedIndex = suppliedPersistedIndex ?? new UmbPropertyValueIndex(persistedValues ?? []);
		const draftIndex = suppliedDraftIndex ?? new UmbPropertyValueIndex(draftValues ?? []);

		// Make array of unique values, based on persistedValues and draftValues. Both alias, culture and segment has to be taken into account. [NL]
		// Each list is unique on its own, so a draft value only takes part when it is not already persisted.
		const uniqueValues = [
			...(persistedValues ?? []),
			...(draftValues ?? []).filter((value) => persistedIndex.find(value.alias, value) === undefined),
		];

		const culturesToProcess = umbVariantIdsToCultures(variantsToProcess);

		// Map unique values to their respective draft values.
		const values = (
			await Promise.all(
				uniqueValues.map((value) => {
					const persistedValue = persistedIndex.find(value.alias, value);

					// Should this value be saved?
					if (culturesToProcess.includes(value.culture ?? null)) {
						const draftValue = draftIndex.find(value.alias, value);

						return this.#processValue(persistedValue, draftValue, variantsToProcess);
					} else {
						// TODO: Check if this promise is needed: [NL]
						return Promise.resolve(persistedValue);
					}
				}),
			)
		).filter((x) => x !== undefined) as Array<T>;

		return _sortContentValuesByVariant(values);
	}

	/**
	 * Builds and saves a value based on selected variants and variants to process.
	 * @param {UmbPotentialContentValueModel | undefined} persistedValue - The persisted value.
	 * @param {UmbPotentialContentValueModel | undefined} draftValue - The draft value.
	 * @param {Array<UmbVariantId>} variantsToProcess - The variants to process.
	 * @returns {Promise<UmbPotentialContentValueModel | undefined>} A promise that resolves to the saved value.
	 */
	async #processValue(
		persistedValue: UmbPotentialContentValueModel | undefined,
		draftValue: UmbPotentialContentValueModel | undefined,
		variantsToProcess: Array<UmbVariantId>,
	): Promise<UmbPotentialContentValueModel | undefined> {
		const editorAlias = draftValue?.editorAlias ?? persistedValue?.editorAlias;
		if (!editorAlias) {
			console.error(`Editor alias not found for ${editorAlias}`, draftValue, persistedValue);
			return draftValue;
		}
		if (!draftValue) {
			// If the draft value does not exists then no need to process.
			return undefined;
		}

		const manifest = this.#resolvers.getManifests(editorAlias)[0];
		if (!manifest) {
			// No resolver found, then we can continue using the draftValue as is.
			return draftValue;
		}

		const api = await createExtensionApi(this, manifest);
		if (!api) {
			// If api is not to be found, then we can continue using the draftValue as is.
			return draftValue;
		}

		// TODO: Setting the manifest on the api is legacy, the implementation should not have to do this. [NL]
		api.manifest = manifest;

		let newValue = draftValue;

		if (api.processValues) {
			// A resolver may emit several groups of inner values.
			// Pair each draft group with its persisted group by the
			// identifier the resolver supplies, not by call order.
			const persistedInnerValues = new Map<string, Array<UmbPotentialContentValueModel>>();
			let persistedFallbackIndex = 0;

			if (persistedValue) {
				await api.processValues(persistedValue, async (values, identifier) => {
					persistedInnerValues.set(
						// Resolvers that do not supply an identifier will fallback to call order.
						identifier ?? (persistedFallbackIndex++).toString(),
						values as unknown as Array<UmbPotentialContentValueModel>,
					);
					return undefined;
				});
			}

			let valuesFallbackIndex = 0;
			newValue =
				(await api.processValues(newValue, async (values, identifier) => {
					// Resolvers that do not supply an identifier will fallback to call order.
					const persistedValues = persistedInnerValues.get(identifier ?? (valuesFallbackIndex++).toString());

					return await this.#processValues(persistedValues, values, variantsToProcess);
				})) ?? newValue;
		}

		if (api.processVariants) {
			// The a property values resolver resolves one value, we need to gather the persisted inner values first, and process them here:
			const persistedVariantsHolder: Array<Array<UmbVariantDataModel>> = [];

			if (persistedValue) {
				await api.processVariants(persistedValue, async (values) => {
					persistedVariantsHolder.push(values as unknown as Array<UmbVariantDataModel>);
					return undefined;
				});
			}

			let valuesIndex = 0;
			newValue =
				(await api.processVariants(newValue, async (values) => {
					// got some values (content and/or settings):
					// but how to get the persisted and the draft of this.....
					const persistedVariants = persistedVariantsHolder[valuesIndex++];

					return await this.#processVariants(
						persistedVariants,
						values,
						variantsToProcess,
						api.compareVariants ?? defaultCompareVariantDataMethod,
						api.compareVariants ? api.variantKey : variantCultureKey,
					);
				})) ?? newValue;
		}

		// the api did not provide a value processor, so we will return the draftValue:
		return newValue;
	}

	/**
	 * Construct variants property of model.
	 * @param {Array<UmbVariantDataModel> | undefined} persistedVariants - The persisted value.
	 * @param {Array<UmbVariantDataModel>} draftVariants - The draft value.
	 * @param {Array<UmbVariantId>} variantsToProcess - The variants to be processed.
	 * @param {(UmbVariantDataModel, UmbVariantDataModel) => boolean} compare - The compare method, which compares the unique properties of the variants.
	 * @param {(UmbVariantDataModel) => string} [key] - Returns a key that is equal exactly when `compare` considers two variants equal. When given, variants are matched by lookup instead of comparing every pair.
	 * @returns {UmbVariantDataModel[]} A new array of variants.
	 */
	#processVariants<VariantModel extends { culture: string | null } = UmbEntityVariantModel>(
		persistedVariants: Array<VariantModel> | undefined,
		draftVariants: Array<VariantModel>,
		variantsToProcess: Array<UmbVariantId>,
		compare: (a: VariantModel, b: VariantModel) => boolean,
		key?: (variant: VariantModel) => string,
	): Array<VariantModel> {
		if (key) {
			return this.#processVariantsByKey(persistedVariants, draftVariants, variantsToProcess, key);
		}

		const persisted = persistedVariants ?? [];
		const draft = draftVariants ?? [];

		// Each variant is taken from the draft when it is being processed, otherwise from the persisted data. When the
		// side it should come from does not have it, it is left out.
		// When a list holds the same variant twice the first one wins.
		// The result lists persisted variants first, then the draft-only ones.
		const result: Array<VariantModel> = [];

		// 1. Every variant in the persisted data, skipping repeats of an earlier persisted variant:
		//    - being processed: use the first matching draft variant, or leave it out when the draft no longer has it.
		//    - not being processed: keep the persisted variant.
		for (let i = 0; i < persisted.length; i++) {
			const variant = persisted[i];
			if (indexOfMatch(persisted, variant, compare, i) !== -1) continue;

			if (variantsToProcess.some((x) => x.compare(variant))) {
				const draftIndex = indexOfMatch(draft, variant, compare, draft.length);
				if (draftIndex !== -1) result.push(draft[draftIndex]);
			} else {
				result.push(variant);
			}
		}

		// 2. Every variant only found in the draft, skipping repeats of an earlier draft variant:
		//    - being processed: add the draft variant.
		//    - not being processed: leave it out, as that draft change is not part of this merge.
		//    The cheap process check runs first, so variants that are not processed never scan the lists.
		for (let i = 0; i < draft.length; i++) {
			const variant = draft[i];
			if (!variantsToProcess.some((x) => x.compare(variant))) continue;
			if (indexOfMatch(persisted, variant, compare, persisted.length) !== -1) continue;
			if (indexOfMatch(draft, variant, compare, i) !== -1) continue;
			result.push(variant);
		}

		return result;
	}

	#processVariantsByKey<VariantModel extends { culture: string | null }>(
		persistedVariants: Array<VariantModel> | undefined,
		draftVariants: Array<VariantModel>,
		variantsToProcess: Array<UmbVariantId>,
		key: (variant: VariantModel) => string,
	): Array<VariantModel> {
		// Index both lists by key. When a list holds the same key twice the first one wins, and the maps
		// keep the order of the lists, so iterating them below follows the original order.
		const persistedByKey = this.#mapFirstByKey(persistedVariants ?? [], key);
		const draftByKey = this.#mapFirstByKey(draftVariants ?? [], key);

		// Each variant is taken from the draft when it is being processed, otherwise from the persisted data. When the
		// side it should come from does not have it, it is left out.
		// The result keeps the order of the pairwise path: persisted variants first, then the draft-only ones.
		const result: Array<VariantModel> = [];

		// 1. Every variant in the persisted data:
		//    - being processed: use the draft variant with the same key, or leave it out when the draft no longer has it.
		//    - not being processed: keep the persisted variant.
		for (const [variantKey, variant] of persistedByKey) {
			const picked = variantsToProcess.some((x) => x.compare(variant)) ? draftByKey.get(variantKey) : variant;
			if (picked) result.push(picked);
		}

		// 2. Every variant only found in the draft (keys present in the persisted data were handled in step 1):
		//    - being processed: add the draft variant.
		//    - not being processed: leave it out, as that draft change is not part of this merge.
		for (const [variantKey, variant] of draftByKey) {
			if (persistedByKey.has(variantKey)) continue;
			if (variantsToProcess.some((x) => x.compare(variant))) result.push(variant);
		}
		return result;
	}

	#mapFirstByKey<VariantModel>(variants: Array<VariantModel>, key: (variant: VariantModel) => string) {
		const map = new Map<string, VariantModel>();
		for (const variant of variants) {
			const variantKey = key(variant);
			if (!map.has(variantKey)) map.set(variantKey, variant);
		}
		return map;
	}
}
