import { UMB_FILTER_MANAGER_CONTEXT } from './filter-manager.context-token.js';
import { UmbFilterValueCoordinatorContext } from './value-resolver/filter-value-coordinator.context.js';
import type { UmbActiveFilterModel, UmbFilterValueModel } from './types.js';
import { UmbContextBase } from '@umbraco-cms/backoffice/class-api';
import { UmbArrayState } from '@umbraco-cms/backoffice/observable-api';
import type { Observable } from '@umbraco-cms/backoffice/observable-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

export interface UmbFacetedResultModel {
	alias: string;
	result: unknown;
}

export class UmbFilterManagerContext extends UmbContextBase {
	#activeFilters = new UmbArrayState<UmbActiveFilterModel>([], (x) => `${x.alias}||${x.unique}`);
	public readonly activeFilters = this.#activeFilters.asObservable();
	public readonly totalActiveValues = this.#activeFilters.asObservablePart((filters) => filters.length);

	#facetedResults = new UmbArrayState<UmbFacetedResultModel>([], (x) => x.alias);

	/**
	 * Resolves what is displayed for active filter values. Keyed by filter alias.
	 */
	public readonly valueCoordinator = new UmbFilterValueCoordinatorContext(this);

	constructor(host: UmbControllerHost) {
		super(host, UMB_FILTER_MANAGER_CONTEXT);
	}

	/**
	 * Add or update a single filter entry identified by alias + unique.
	 * @param filter
	 */
	public setFilter(filter: UmbActiveFilterModel): void {
		const key = `${filter.alias}||${filter.unique}`;
		if (this.#activeFilters.getHasOne(key)) {
			this.#activeFilters.updateOne(key, filter);
		} else {
			this.#activeFilters.append([filter]);
		}
	}

	/**
	 * Atomically replace all entries for a given alias.
	 * @param alias
	 * @param entries
	 */
	public setFilterValues(alias: string, entries: Array<{ unique: string; value: unknown }>): void {
		const current = this.#activeFilters.getValue();
		const kept = current.filter((f) => f.alias !== alias);
		const added = entries.map((e) => ({ alias, unique: e.unique, value: e.value }));
		this.#activeFilters.setValue([...kept, ...added]);
	}

	/**
	 * Observable for all active filter entries for a given alias.
	 * @param alias
	 */
	public activeFiltersByAlias(alias: string): Observable<Array<UmbActiveFilterModel>> {
		return this.#activeFilters.asObservablePart((filters) => filters.filter((f) => f.alias === alias));
	}

	/**
	 * Clear all entries for a given alias.
	 * @param alias
	 */
	public clearFilter(alias: string): void {
		const current = this.#activeFilters.getValue();
		this.#activeFilters.setValue(current.filter((f) => f.alias !== alias));
	}

	/**
	 * Clear a single active filter entry identified by alias + unique.
	 * @param alias
	 * @param unique
	 */
	public clearActiveFilter(alias: string, unique: string): void {
		const key = `${alias}||${unique}`;
		this.#activeFilters.remove([key]);
	}

	/**
	 * Clear all active filters.
	 */
	public clearAllFilters(): void {
		this.#activeFilters.setValue([]);
	}

	/**
	 * Get all currently active filter values (without runtime keys).
	 */
	public async getActiveFilterValues(): Promise<Array<UmbFilterValueModel>> {
		return this.#activeFilters.getValue().map(({ alias, value }) => ({ alias, value }));
	}

	/**
	 * Get the values of one filter's active entries. A filter can have several, so this is always an array.
	 * @template T - The type of the filter's values. Values are stored as `unknown`, so this is not checked.
	 * @param {string} alias - The alias of the filter.
	 * @returns {Promise<Array<T>>} The filter's active values, empty when it has none.
	 */
	public async getActiveFilterValuesByAlias<T = unknown>(alias: string): Promise<Array<T>> {
		return this.#activeFilters
			.getValue()
			.filter((filter) => filter.alias === alias)
			.map((filter) => filter.value as T);
	}

	/**
	 * Replace all faceted results. Filters without a result in `results` no longer have one.
	 * @param {Array<UmbFacetedResultModel>} results - The faceted result of each filter, keyed by filter alias.
	 */
	public setFacetedResults(results: Array<UmbFacetedResultModel>): void {
		this.#facetedResults.setValue(results);
	}

	/**
	 * Observable for the faceted result of a given alias.
	 * @param alias
	 */
	public facetedResultByAlias(alias: string): Observable<unknown> {
		return this.#facetedResults.asObservablePart((results) => results.find((r) => r.alias === alias)?.result);
	}

	/**
	 * Clear all faceted results.
	 */
	public clearFacetedResults(): void {
		this.#facetedResults.setValue([]);
	}
}
