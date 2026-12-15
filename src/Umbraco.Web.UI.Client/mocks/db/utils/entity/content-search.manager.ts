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

		return this._find(
			{
				...rest,
				filter: (item) => {
					if (filter && !filter(item)) return false;
					if (parentId && item.parent?.id !== parentId) return false;
					if (trashed !== undefined && trashed !== null && (item.isTrashed ?? false) !== trashed) return false;
					if (allowedContentTypeIds?.length) {
						const contentTypeId = this.#args.getContentTypeId(item);
						if (!contentTypeId || !allowedContentTypeIds.includes(contentTypeId)) return false;
					}
					return true;
				},
			},
			(item) => [...variantNames(item, culture), ...(this.#args.getSearchableText?.(item) ?? [])],
		);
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
