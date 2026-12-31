const { http, HttpResponse } = window.MockServiceWorker;
import { umbMemberMockDb } from '../../db/member.db.js';
import { UMB_SLUG } from './slug.js';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';

export const itemHandlers = [
	http.get(umbracoPath(`/item${UMB_SLUG}/search`), ({ request }) => {
		const searchParams = new URL(request.url).searchParams;
		const result = umbMemberMockDb.search.find({
			query: searchParams.get('query') ?? '',
			skip: Number(searchParams.get('skip')) || 0,
			take: Number(searchParams.get('take')) || 100,
			allowedContentTypeIds: searchParams.getAll('allowedMemberTypes'),
		});
		const response = {
			total: result.total,
			items: result.items.map((item) => umbMemberMockDb.item.toItemResponseModel(item)),
		};

		return HttpResponse.json(response);
	}),

	http.get(umbracoPath(`/item${UMB_SLUG}`), ({ request }) => {
		const url = new URL(request.url);
		const ids = url.searchParams.getAll('id');
		if (!ids) return;
		const items = umbMemberMockDb.item.getItems(ids);
		return HttpResponse.json(items);
	}),
];
