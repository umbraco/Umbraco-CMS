const { http, HttpResponse } = window.MockServiceWorker;
import { umbMediaMockDb } from '../../db/media.db.js';
import { UMB_SLUG } from './slug.js';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';

export const itemHandlers = [
	http.get(umbracoPath(`/item${UMB_SLUG}/search`), ({ request }) => {
		const searchParams = new URL(request.url).searchParams;
		const trashed = searchParams.get('trashed');
		const result = umbMediaMockDb.search.find({
			query: searchParams.get('query') ?? '',
			skip: Number(searchParams.get('skip')) || 0,
			take: Number(searchParams.get('take')) || 100,
			parentId: searchParams.get('parentId'),
			trashed: trashed === null ? null : trashed === 'true',
			culture: searchParams.get('culture'),
			allowedContentTypeIds: searchParams.getAll('allowedMediaTypes'),
		});
		const response = {
			total: result.total,
			items: result.items.map((item) => umbMediaMockDb.item.toItemResponseModel(item)),
		};

		return HttpResponse.json(response);
	}),

	// The picker's search results show the path to each hit, which it resolves through this endpoint. Without a
	// handler the request falls through to the dev server's index.html and search never resolves.
	http.get(umbracoPath(`/item${UMB_SLUG}/ancestors`), ({ request }) => {
		const url = new URL(request.url);
		const ids = url.searchParams.getAll('id');

		const response = ids.map((id) => ({
			id,
			ancestors: umbMediaMockDb.tree
				.getAncestorsOf({ descendantId: id })
				.flatMap((ancestor) => umbMediaMockDb.item.getItems([ancestor.id])),
		}));

		return HttpResponse.json(response);
	}),

	http.get(umbracoPath(`/item${UMB_SLUG}`), ({ request }) => {
		const url = new URL(request.url);
		const ids = url.searchParams.getAll('id');
		if (!ids) return;
		const items = umbMediaMockDb.item.getItems(ids);
		return HttpResponse.json(items);
	}),
];
