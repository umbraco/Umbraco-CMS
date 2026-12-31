import type { UmbBlockDataValueModel, UmbBlockExposeModel, UmbBlockValueDataPropertiesBaseType } from '../types.js';
import { umbBlockExposeSortCompare } from '../utils/block-expose-sort-compare.function.js';
import type { UmbEntryValueModel } from '@umbraco-cms/backoffice/content';
import type { UmbPropertyValueResolver } from '@umbraco-cms/backoffice/property';

export type UmbBlockValuesCallback = (
	values: Array<UmbBlockDataValueModel>,
	identifier?: string,
) => Promise<Array<UmbBlockDataValueModel> | undefined>;

export abstract class UmbBlockValueResolver<ValueType> implements UmbPropertyValueResolver<
	UmbEntryValueModel<ValueType>,
	UmbBlockDataValueModel,
	UmbBlockExposeModel
> {
	abstract processValues(
		property: UmbEntryValueModel<ValueType>,
		valuesCallback: UmbBlockValuesCallback,
	): Promise<UmbEntryValueModel<ValueType>>;

	protected async _processValueBlockData<ValueType extends UmbBlockValueDataPropertiesBaseType>(
		value: ValueType,
		valuesCallback: UmbBlockValuesCallback,
	) {
		const contentData = await Promise.all(
			(value.contentData ?? []).map(async (entry) => ({
				...entry,
				// We do not know for sure if the same key could be used for both content and settings data, so we prefix the key with the type to ensure uniqueness.
				values: (await valuesCallback(entry.values, `contentData:${entry.key}`)) ?? [],
			})),
		);
		const settingsData = await Promise.all(
			(value.settingsData ?? []).map(async (entry) => ({
				...entry,
				// We do not know for sure if the same key could be used for both content and settings data, so we prefix the key with the type to ensure uniqueness.
				values: (await valuesCallback(entry.values, `settingsData:${entry.key}`)) ?? [],
			})),
		);
		return { ...value, contentData, settingsData };
	}

	abstract processVariants(
		property: UmbEntryValueModel<ValueType>,
		variantsCallback: (values: Array<UmbBlockExposeModel>) => Promise<Array<UmbBlockExposeModel> | undefined>,
	): Promise<UmbEntryValueModel<ValueType>>;

	protected async _processVariantBlockData<ValueType extends UmbBlockValueDataPropertiesBaseType>(
		value: ValueType,
		variantsCallback: (values: Array<UmbBlockExposeModel>) => Promise<Array<UmbBlockExposeModel> | undefined>,
	) {
		const expose = [...((await variantsCallback(value.expose ?? [])) ?? [])].sort(umbBlockExposeSortCompare);
		return { ...value, expose };
	}

	compareVariants(a: UmbBlockExposeModel, b: UmbBlockExposeModel) {
		return a.contentKey === b.contentKey && a.culture === b.culture;
	}

	variantKey(variant: UmbBlockExposeModel) {
		return `${variant.contentKey}|${variant.culture}`;
	}

	destroy(): void {}
}
