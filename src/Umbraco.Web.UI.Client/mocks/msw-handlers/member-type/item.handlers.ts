const { http, HttpResponse } = window.MockServiceWorker;
import { umbMemberTypeMockDb } from '../../db/member-type.db.js';
import { UMB_SLUG } from './slug.js';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';

export const itemHandlers = [
	http.get(umbracoPath(`/item${UMB_SLUG}/search`), ({ request }) => {
		const searchParams = new URL(request.url).searchParams;
		const result = umbMemberTypeMockDb.search.find({
			query: searchParams.get('query') ?? '',
			skip: Number(searchParams.get('skip')) || 0,
			take: Number(searchParams.get('take')) || 100,
			filter: (item) => !item.isFolder,
			sort: (a, b) => a.name.localeCompare(b.name),
		});
		const response = {
			total: result.total,
			items: result.items.map((item) => umbMemberTypeMockDb.item.toItemResponseModel(item)),
		};

		return HttpResponse.json(response);
	}),

	http.get(umbracoPath(`/item${UMB_SLUG}`), ({ request }) => {
		const ids = new URL(request.url).searchParams.getAll('id');
		if (!ids) return;
		const items = umbMemberTypeMockDb.item.getItems(ids);
		return HttpResponse.json(items);
	}),
];
