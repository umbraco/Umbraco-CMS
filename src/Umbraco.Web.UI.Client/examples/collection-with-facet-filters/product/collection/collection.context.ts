import { EXAMPLE_PRODUCT_COLLECTION_PRODUCT_CATEGORY_FILTER_ALIAS } from './filter/product-category/constants.js';
import { EXAMPLE_PRODUCT_COLLECTION_PRODUCT_COLOR_FILTER_ALIAS } from './filter/product-color/constants.js';
import { EXAMPLE_PRODUCT_COLLECTION_PRODUCT_PRICE_FILTER_ALIAS } from './filter/product-price/constants.js';
import { EXAMPLE_PRODUCT_COLLECTION_PRODUCT_SIZE_FILTER_ALIAS } from './filter/product-size/constants.js';
import type { ExampleProductPriceFilterValueModel } from './filter/product-price/types.js';
import { EXAMPLE_PRODUCT_TABLE_COLLECTION_VIEW_ALIAS } from './table-view/constants.js';
import type {
	ExampleProductCollectionFilterModel,
	ExampleProductCollectionFacetsModel,
	ExampleProductCollectionItemModel,
} from './repository/types.js';
import { UmbDefaultCollectionContext } from '@umbraco-cms/backoffice/collection';
import type { UmbFacetedPagedModel } from '@umbraco-cms/backoffice/repository';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbFacetedResultModel } from '@umbraco-cms/backoffice/filter';

/**
 * Maps the active filter values to the product repository's filter model, and the repository's facets back to
 * the filters, so the repository never deals with filter aliases.
 */
export class ExampleProductCollectionContext extends UmbDefaultCollectionContext<
	ExampleProductCollectionItemModel,
	ExampleProductCollectionFilterModel
> {
	constructor(host: UmbControllerHost) {
		super(host, EXAMPLE_PRODUCT_TABLE_COLLECTION_VIEW_ALIAS);
	}

	protected override async _getFilterArgs(): Promise<Partial<ExampleProductCollectionFilterModel>> {
		const args: Partial<ExampleProductCollectionFilterModel> = {};

		const categories = await this.filtering.getActiveFilterValuesByAlias<string>(
			EXAMPLE_PRODUCT_COLLECTION_PRODUCT_CATEGORY_FILTER_ALIAS,
		);
		if (categories.length) args.categories = categories;

		const sizes = await this.filtering.getActiveFilterValuesByAlias<string>(
			EXAMPLE_PRODUCT_COLLECTION_PRODUCT_SIZE_FILTER_ALIAS,
		);
		if (sizes.length) args.sizes = sizes;

		const colors = await this.filtering.getActiveFilterValuesByAlias<string>(
			EXAMPLE_PRODUCT_COLLECTION_PRODUCT_COLOR_FILTER_ALIAS,
		);
		if (colors.length) args.colors = colors;

		const priceLimits = await this.filtering.getActiveFilterValuesByAlias<ExampleProductPriceFilterValueModel>(
			EXAMPLE_PRODUCT_COLLECTION_PRODUCT_PRICE_FILTER_ALIAS,
		);
		if (priceLimits.length) {
			args.priceRange = {
				min: priceLimits.find((limit) => limit.key === 'min')?.amount ?? 0,
				max: priceLimits.find((limit) => limit.key === 'max')?.amount ?? Number.MAX_SAFE_INTEGER,
			};
		}

		return args;
	}

	protected override _getFacetedResults(
		data: UmbFacetedPagedModel<ExampleProductCollectionItemModel, ExampleProductCollectionFacetsModel>,
	): Array<UmbFacetedResultModel> {
		return [
			{ alias: EXAMPLE_PRODUCT_COLLECTION_PRODUCT_CATEGORY_FILTER_ALIAS, result: data.facets.categories },
			{ alias: EXAMPLE_PRODUCT_COLLECTION_PRODUCT_SIZE_FILTER_ALIAS, result: data.facets.sizes },
			{ alias: EXAMPLE_PRODUCT_COLLECTION_PRODUCT_COLOR_FILTER_ALIAS, result: data.facets.colors },
			{ alias: EXAMPLE_PRODUCT_COLLECTION_PRODUCT_PRICE_FILTER_ALIAS, result: data.facets.priceRange },
		];
	}
}

export { ExampleProductCollectionContext as api };
