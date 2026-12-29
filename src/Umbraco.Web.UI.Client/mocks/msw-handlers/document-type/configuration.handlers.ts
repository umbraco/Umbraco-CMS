const { http, HttpResponse } = window.MockServiceWorker;
import { umbDocumentTypeMockDb } from '../../db/document-type.db.js';
import { UMB_SLUG } from './slug.js';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';

export const configurationHandlers = [
	http.get(umbracoPath(`${UMB_SLUG}/configuration`), () => {
		return HttpResponse.json(umbDocumentTypeMockDb.getConfiguration());
	}),
	http.get(umbracoPath(`${UMB_SLUG}/cleanup-configuration`), ({ request }) => {
		const alias = new URL(request.url).searchParams.get('alias') ?? '';
		return HttpResponse.json(umbDocumentTypeMockDb.getCleanupConfiguration(alias));
	}),
];
