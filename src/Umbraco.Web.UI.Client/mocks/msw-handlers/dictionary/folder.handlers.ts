const { http, HttpResponse } = window.MockServiceWorker;
import { umbDictionaryMockDb } from '../../db/dictionary.db.js';
import { UMB_SLUG } from './slug.js';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import type { CreateFolderRequestModel, UpdateFolderResponseModel } from '@umbraco-cms/backoffice/external/backend-api';

export const folderHandlers = [
	http.get<{ id: string }>(umbracoPath(`${UMB_SLUG}/folder/:id/export`), ({ params }) => {
		const folder = umbDictionaryMockDb.readFolder(params.id);
		if (!folder) return new HttpResponse(null, { status: 404 });
		return new HttpResponse(`<DictionaryFolder Key="${folder.id}" Name="${folder.name}" />`, {
			status: 200,
			headers: { 'Content-Type': 'application/octet-stream' },
		});
	}),

	http.post<object, CreateFolderRequestModel>(umbracoPath(`${UMB_SLUG}/folder`), async ({ request }) => {
		const requestBody = await request.json();
		if (!requestBody) return new HttpResponse(null, { status: 400 });

		const id = umbDictionaryMockDb.createFolder(requestBody);

		return new HttpResponse(null, {
			status: 201,
			headers: {
				Location: request.url + '/' + id,
				'Umb-Generated-Resource': id,
			},
		});
	}),

	http.get<{ id: string }>(umbracoPath(`${UMB_SLUG}/folder/:id`), ({ params }) => {
		const id = params.id;
		if (!id) return new HttpResponse(null, { status: 400 });
		const response = umbDictionaryMockDb.readFolder(id);
		if (!response) return new HttpResponse(null, { status: 404 });
		return HttpResponse.json(response);
	}),

	http.put<{ id: string }, UpdateFolderResponseModel>(
		umbracoPath(`${UMB_SLUG}/folder/:id`),
		async ({ request, params }) => {
			const id = params.id;
			if (!id) return new HttpResponse(null, { status: 400 });
			const requestBody = await request.json();
			if (!requestBody) return new HttpResponse(null, { status: 400 });
			umbDictionaryMockDb.updateFolder(id, requestBody);
			return new HttpResponse(null, { status: 200 });
		},
	),

	http.delete<{ id: string }>(umbracoPath(`${UMB_SLUG}/folder/:id`), ({ params }) => {
		const id = params.id;
		if (!id) return new HttpResponse(null, { status: 400 });
		umbDictionaryMockDb.deleteFolder(id);
		return new HttpResponse(null, { status: 200 });
	}),
];
