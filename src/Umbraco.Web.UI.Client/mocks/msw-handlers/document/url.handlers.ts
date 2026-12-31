const { http, HttpResponse } = window.MockServiceWorker;
import { umbDocumentMockDb } from '../../db/document.db.js';
import { UMB_SLUG } from './slug.js';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import type {
	DocumentUrlInfoModel,
	GetDocumentUrlsResponse,
} from '@umbraco-cms/backoffice/external/backend-api';

export const urlHandlers = [
	http.get(umbracoPath(`${UMB_SLUG}/:id/preview-url`), ({ params, request }) => {
		const id = params.id as string;
		if (!id) return new HttpResponse(null, { status: 400 });

		try {
			umbDocumentMockDb.detail.read(id);
		} catch {
			return new HttpResponse(null, { status: 404 });
		}

		const url = new URL(request.url);
		const providerAlias = url.searchParams.get('providerAlias') ?? 'umbDocumentUrlProvider';
		const culture = url.searchParams.get('culture');
		const segment = url.searchParams.get('segment');

		// Mirrors the default URL provider, which returns a relative URL to the preview app.
		const response: DocumentUrlInfoModel = {
			url: `preview?id=${id}&culture=${culture ?? ''}&segment=${segment ?? ''}`,
			culture,
			provider: providerAlias,
			isExternal: false,
			message: null,
		};

		return HttpResponse.json(response);
	}),

	http.get(umbracoPath(`${UMB_SLUG}/urls`), ({ request }) => {
		const url = new URL(request.url);
		const ids = url.searchParams.getAll('id');
		if (!ids.length) return new HttpResponse(null, { status: 400 });

		// When a culture is provided, variant URLs are restricted to that culture (invariant URLs, which have
		// no culture, are always kept). This mirrors the Management API's document URLs endpoint.
		const culture = url.searchParams.get('culture');

		const response: GetDocumentUrlsResponse = ids.map((id) => ({
			id,
			urlInfos: umbDocumentMockDb.url
				.getUrls(id)
				.filter((urlInfo) => !culture || urlInfo.culture === null || urlInfo.culture === culture)
				.map((urlInfo) => ({
					...urlInfo,
					message: null,
					provider: 'Default',
					isExternal: false,
				})),
		}));

		return HttpResponse.json(response);
	}),
];
