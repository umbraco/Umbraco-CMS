import type { UmbMockDBBase } from '../mock-db-base.js';
import type { UmbMockEntitySearchOptions } from './entity-search.manager.js';
import { UmbMockEntitySearchManager } from './entity-search.manager.js';

type UmbMockContentModel = {
	id: string;
	variants: Array<{ culture?: string | null; name: string }>;
	parent?: { id: string } | null;
	isTrashed?: boolean;
};

export interface UmbMockContentSearchOptions<T> extends UmbMockEntitySearchOptions<T> {
	/** Matches the query against the names of this culture and the invariant name. No culture matches every name. */
	culture?: string | null;
	/** Only content directly under this parent. */
	parentId?: string | null;
	/** `true` gives only trashed content, `false` only content that is not trashed, and no value gives both. */
	trashed?: boolean | null;
	/** Only content of these content types. Ignored when empty. */
	allowedContentTypeIds?: Array<string>;
}

export interface UmbMockContentSearchManagerArgs<T> {
	getContentTypeId: (item: T) => string | null | undefined;
	/** Text a query also matches, besides the variant names. */
	getSearchableText?: (item: T) => Array<string>;
}

const variantNames = (item: UmbMockContentModel, culture: string | null) =>
	item.variants
		.filter((variant) => culture === null || !variant.culture || variant.culture === culture)
		.map((variant) => variant.name);

export class UmbMockContentSearchManager<T extends UmbMockContentModel> extends UmbMockEntitySearchManager<T> {
	#args: UmbMockContentSearchManagerArgs<T>;

	constructor(db: UmbMockDBBase<T>, args: UmbMockContentSearchManagerArgs<T>) {
		super(db, (item) => [...variantNames(item, null), ...(args.getSearchableText?.(item) ?? [])]);
		this.#args = args;
	}

	override find(options: UmbMockContentSearchOptions<T>) {
		const { culture = null, parentId, trashed, allowedContentTypeIds, filter, ...rest } = options;
		const predicates = this.#createPredicates({ filter, parentId, trashed, allowedContentTypeIds });

		return this._find({ ...rest, filter: (item) => predicates.every((predicate) => predicate(item)) }, (item) => [
			...variantNames(item, culture),
			...(this.#args.getSearchableText?.(item) ?? []),
		]);
	}

	#createPredicates(
		options: Pick<UmbMockContentSearchOptions<T>, 'filter' | 'parentId' | 'trashed' | 'allowedContentTypeIds'>,
	): Array<(item: T) => boolean> {
		const { filter, parentId, trashed, allowedContentTypeIds } = options;
		const predicates: Array<(item: T) => boolean> = [];

		if (filter) predicates.push(filter);
		if (parentId) predicates.push((item) => item.parent?.id === parentId);
		if (typeof trashed === 'boolean') predicates.push((item) => (item.isTrashed ?? false) === trashed);
		if (allowedContentTypeIds?.length) {
			predicates.push((item) => allowedContentTypeIds.includes(this.#args.getContentTypeId(item) ?? ''));
		}

		return predicates;
	}

	/**
	 * Every term of the query must appear in some searchable text, like the server's free-text search of an index.
	 * @param {Array<string>} texts The content's searchable text, lower case.
	 * @param {string} query The query, trimmed and lower case.
	 * @returns {boolean} Whether every term matches.
	 */
	protected override _matchesQuery(texts: Array<string>, query: string): boolean {
		return query.split(/\s+/).every((term) => texts.some((text) => text.includes(term)));
	}
}
