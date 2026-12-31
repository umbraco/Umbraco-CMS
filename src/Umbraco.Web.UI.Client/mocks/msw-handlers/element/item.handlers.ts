const { http, HttpResponse } = window.MockServiceWorker;
import { umbElementMockDb } from '../../db/element.db.js';
import { UMB_SLUG } from './slug.js';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';

export const itemHandlers = [
	http.get(umbracoPath(`/item${UMB_SLUG}/search`), ({ request }) => {
		const searchParams = new URL(request.url).searchParams;
		const trashed = searchParams.get('trashed');
		const result = umbElementMockDb.search.find({
			query: searchParams.get('query') ?? '',
			skip: Number(searchParams.get('skip')) || 0,
			take: Number(searchParams.get('take')) || 100,
			parentId: searchParams.get('parentId'),
			trashed: trashed === null ? null : trashed === 'true',
			culture: searchParams.get('culture'),
			allowedContentTypeIds: searchParams.getAll('allowedElementTypes'),
			filter: (item) => !item.isFolder,
		});
		const response = {
			total: result.total,
			items: result.items.map((item) => umbElementMockDb.item.toItemResponseModel(item)),
		};
		return HttpResponse.json(response);
	}),

	http.get(umbracoPath(`/item${UMB_SLUG}/ancestors`), ({ request }) => {
		const url = new URL(request.url);
		const ids = url.searchParams.getAll('id');

		const response = ids.map((id) => ({
			id,
			ancestors: umbElementMockDb.tree
				.getAncestorIds(id)
				.map((ancestor) => umbElementMockDb.read(ancestor.id))
				.filter((ancestor) => ancestor !== undefined)
				.map((ancestor) => ({ id: ancestor.id, name: ancestor.name, flags: ancestor.flags })),
		}));

		return HttpResponse.json(response);
	}),

	http.get(umbracoPath(`/item${UMB_SLUG}`), ({ request }) => {
		const url = new URL(request.url);
		const ids = url.searchParams.getAll('id');
		if (!ids) return;
		const items = umbElementMockDb.item.getItems(ids);
		return HttpResponse.json(items);
	}),
];
