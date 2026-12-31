import type { UmbMockDBBase } from '../mock-db-base.js';
import { pagedResult } from '../paged-result.js';

const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export interface UmbMockEntitySearchOptions<T> {
	query: string;
	skip?: number;
	take?: number;
	/** Further narrows the result to the entities the caller is about. */
	filter?: (item: T) => boolean;
	/** Orders the matches before they are paged. No sort keeps the order of the DB. */
	sort?: (a: T, b: T) => number;
}

/**
 * Finds the entities of a mock DB that match a search query. It returns the stored models; mapping them to a response
 * is up to the caller, so the same search can serve item, tree and index endpoints.
 */
export class UmbMockEntitySearchManager<T extends { id: string }> {
	#db: UmbMockDBBase<T>;
	#getSearchableText: (item: T) => Array<string>;

	/**
	 * @param {UmbMockDBBase<T>} db The DB to search.
	 * @param {(item: T) => Array<string>} getSearchableText The text a query is matched against.
	 */
	constructor(db: UmbMockDBBase<T>, getSearchableText: (item: T) => Array<string>) {
		this.#db = db;
		this.#getSearchableText = getSearchableText;
	}

	/**
	 * Finds the entities the way the server's search does: a query that is an id matches that entity only, otherwise it
	 * matches the entity's searchable text, case insensitive. No query matches every entity.
	 * @param {UmbMockEntitySearchOptions<T>} options The query, filter and paging.
	 * @returns {{ items: Array<T>, total: number }} A page of matching entities and the total number of matches.
	 */
	find(options: UmbMockEntitySearchOptions<T>) {
		return this._find(options, this.#getSearchableText);
	}

	protected _find(options: UmbMockEntitySearchOptions<T>, getSearchableText: (item: T) => Array<string>) {
		const { query, skip = 0, take = 100, filter, sort } = options;
		const queryLower = query.trim().toLowerCase();
		const queryIsId = GUID_PATTERN.test(queryLower);

		const matches = this.#db.getAll().filter((item) => {
			if (filter && !filter(item)) return false;
			if (!queryLower) return true;
			if (queryIsId) return item.id.toLowerCase() === queryLower;
			const texts = getSearchableText(item).map((text) => text?.toLowerCase() ?? '');
			return this._matchesQuery(texts, queryLower);
		});

		if (sort) matches.sort(sort);
		return pagedResult(matches, skip, take);
	}

	/**
	 * Whether a query matches an entity's searchable text. The whole query must appear in one text, like the
	 * server's name search for entities that are not indexed.
	 * @param {Array<string>} texts The entity's searchable text, lower case.
	 * @param {string} query The query, trimmed and lower case.
	 * @returns {boolean} Whether the query matches.
	 */
	protected _matchesQuery(texts: Array<string>, query: string): boolean {
		return texts.some((text) => text.includes(query));
	}
}
