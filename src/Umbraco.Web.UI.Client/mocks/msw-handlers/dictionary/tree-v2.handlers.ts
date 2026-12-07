const { http, HttpResponse } = window.MockServiceWorker;
import { umbDictionaryMockDb } from '../../db/dictionary.db.js';
import { UMB_SLUG } from './slug.js';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import type { DictionaryTreeItemResponseModel } from '@umbraco-cms/backoffice/external/backend-api';

const filterFoldersOnly = (
	response: { items: Array<DictionaryTreeItemResponseModel>; total: number },
	foldersOnly: boolean,
) => {
	if (!foldersOnly) return response;
	const items = response.items.filter((item) => item.isFolder);
	return { items, total: items.length };
};

export const treeV2Handlers = [
	http.get(umbracoPath(`/tree${UMB_SLUG}/root`, 'v2'), ({ request }) => {
		const searchParams = new URL(request.url).searchParams;
		const skip = Number(searchParams.get('skip'));
		const take = Number(searchParams.get('take'));
		const foldersOnly = searchParams.get('foldersOnly') === 'true';
		const response = umbDictionaryMockDb.tree.getRoot({ skip, take });
		return HttpResponse.json(filterFoldersOnly(response, foldersOnly));
	}),

	http.get(umbracoPath(`/tree${UMB_SLUG}/children`, 'v2'), ({ request }) => {
		const searchParams = new URL(request.url).searchParams;
		const parentId = searchParams.get('parentId');
		if (!parentId) return;
		const skip = Number(searchParams.get('skip'));
		const take = Number(searchParams.get('take'));
		const foldersOnly = searchParams.get('foldersOnly') === 'true';
		const response = umbDictionaryMockDb.tree.getChildrenOf({ parentId, skip, take });
		return HttpResponse.json(filterFoldersOnly(response, foldersOnly));
	}),

	http.get(umbracoPath(`/tree${UMB_SLUG}/ancestors`, 'v2'), ({ request }) => {
		const searchParams = new URL(request.url).searchParams;
		const descendantId = searchParams.get('descendantId');
		if (!descendantId) return;
		const response = umbDictionaryMockDb.tree.getAncestorsOf({ descendantId });
		return HttpResponse.json(response);
	}),
];
