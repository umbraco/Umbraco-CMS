const { http, HttpResponse } = window.MockServiceWorker;
import { createProblemDetails } from '../../utils.js';
import { documentTypeReference, umbElementMockDb } from '../../db/element.db.js';
import { UMB_SLUG } from './slug.js';
import type {
	PublishedElementResponseModel,
	PublishElementRequestModel,
	UnpublishElementRequestModel,
} from '@umbraco-cms/backoffice/external/backend-api';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';

export const publishingHandlers = [
	http.put(umbracoPath(`${UMB_SLUG}/:id/publish`), async ({ request, params }) => {
		const id = params.id as string;
		if (!id) return new HttpResponse(null, { status: 400 });
		const requestBody = (await request.json()) as PublishElementRequestModel;
		if (!requestBody) return new HttpResponse(null, { status: 400, statusText: 'no body found' });

		try {
			umbElementMockDb.publishing.publish(id, requestBody);
			return new HttpResponse(null, { status: 200 });
		} catch (error) {
			if (error instanceof Error) {
				return HttpResponse.json(createProblemDetails({ title: 'Publish', detail: error.message }), { status: 400 });
			}
			throw new Error('An error occurred while publishing the element');
		}
	}),

	http.get(umbracoPath(`${UMB_SLUG}/:id/published`), ({ params }) => {
		const id = params.id as string;
		if (!id) return new HttpResponse(null, { status: 400 });

		const element = umbElementMockDb.detail.read(id);
		if (!element?.documentType) return new HttpResponse(null, { status: 404 });

		return HttpResponse.json<PublishedElementResponseModel>({
			documentType: documentTypeReference(element.documentType.id),
			id: element.id,
			isTrashed: element.isTrashed,
			values: element.values,
			variants: element.variants,
			flags: element.flags,
		});
	}),

	http.put(umbracoPath(`${UMB_SLUG}/:id/unpublish`), async ({ request, params }) => {
		const id = params.id as string;
		if (!id) return new HttpResponse(null, { status: 400 });
		const requestBody = (await request.json()) as UnpublishElementRequestModel;
		if (!requestBody) return new HttpResponse(null, { status: 400, statusText: 'no body found' });
		umbElementMockDb.publishing.unpublish(id, requestBody);
		return new HttpResponse(null, { status: 200 });
	}),
];
