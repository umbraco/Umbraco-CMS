const { http, HttpResponse } = window.MockServiceWorker;

import { umbDocumentMockDb } from '../db/document.db.js';
import { umbDocumentTypeMockDb } from '../db/document-type.db.js';
import { umbElementMockDb } from '../db/element.db.js';
import { umbMediaMockDb } from '../db/media.db.js';
import { umbMediaTypeMockDb } from '../db/media-type.db.js';
import { umbMemberMockDb } from '../db/member.db.js';
import { umbMemberTypeMockDb } from '../db/member-type.db.js';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import type {
	IndexResponseModel,
	PagedIndexResponseModel,
	SearchDocumentResponseModel,
	SearchRequestModel,
	SearchResultResponseModel,
} from '@umbraco-cms/backoffice/external/backend-api';
import {
	HealthStatusModel,
	PublishableVariantStateModel,
	UmbracoObjectTypesModel,
} from '@umbraco-cms/backoffice/external/backend-api';

type UmbMockVariant = { culture?: string | null; name: string; state?: string | null };

type UmbMockIndexedEntity = { id: string; variants: Array<UmbMockVariant>; isTrashed?: boolean };

type UmbMockIndexSearchOptions = { query: string; culture?: string | null; skip?: number; take?: number };

interface UmbMockIndex {
	indexAlias: string;
	objectType: UmbracoObjectTypesModel;
	find: (options: UmbMockIndexSearchOptions) => { items: Array<UmbMockIndexedEntity>; total: number };
	getIcon: (entity: UmbMockIndexedEntity) => string | null | undefined;
}

const isPublished = (variant: UmbMockVariant) =>
	variant.state === PublishableVariantStateModel.PUBLISHED ||
	variant.state === PublishableVariantStateModel.PUBLISHED_PENDING_CHANGES;

/** The indexes search the mock DBs, so they always hold the entities of the active data set. */
const mockIndexes: Array<UmbMockIndex> = [
	{
		indexAlias: 'Umb_Content',
		objectType: UmbracoObjectTypesModel.DOCUMENT,
		find: (options) => umbDocumentMockDb.search.find(options),
		getIcon: (entity) => umbDocumentTypeMockDb.read(umbDocumentMockDb.read(entity.id)!.documentType.id)?.icon,
	},
	{
		indexAlias: 'Umb_PublishedContent',
		objectType: UmbracoObjectTypesModel.DOCUMENT,
		find: (options) =>
			umbDocumentMockDb.search.find({
				...options,
				trashed: false,
				filter: (document) => document.variants.some(isPublished),
			}),
		getIcon: (entity) => umbDocumentTypeMockDb.read(umbDocumentMockDb.read(entity.id)!.documentType.id)?.icon,
	},
	{
		indexAlias: 'Umb_Media',
		objectType: UmbracoObjectTypesModel.MEDIA,
		find: (options) => umbMediaMockDb.search.find(options),
		getIcon: (entity) => umbMediaTypeMockDb.read(umbMediaMockDb.read(entity.id)!.mediaType.id)?.icon,
	},
	{
		indexAlias: 'Umb_Members',
		objectType: UmbracoObjectTypesModel.MEMBER,
		find: (options) => umbMemberMockDb.search.find(options),
		getIcon: (entity) => umbMemberTypeMockDb.read(umbMemberMockDb.read(entity.id)!.memberType.id)?.icon,
	},
	{
		indexAlias: 'Umb_Elements',
		objectType: UmbracoObjectTypesModel.ELEMENT,
		find: (options) => umbElementMockDb.search.find({ ...options, filter: (element) => !element.isFolder }),
		getIcon: (entity) => {
			const elementTypeId = umbElementMockDb.read(entity.id)?.documentType?.id;
			return elementTypeId ? umbDocumentTypeMockDb.read(elementTypeId)?.icon : null;
		},
	},
];

/** Indexes the server reports as rebuilding; a rebuild completes over a server event, which MSW cannot raise. */
const rebuildingIndexes = new Set<string>();

const getIndex = (indexAlias: string | null | undefined) => mockIndexes.find((x) => x.indexAlias === indexAlias);

const toIndexResponse = (index: UmbMockIndex): IndexResponseModel => {
	const documentCount = index.find({ query: '', take: 0 }).total;
	let healthStatus: HealthStatusModel = documentCount > 0 ? HealthStatusModel.HEALTHY : HealthStatusModel.EMPTY;
	if (rebuildingIndexes.has(index.indexAlias)) healthStatus = HealthStatusModel.REBUILDING;
	return { indexAlias: index.indexAlias, providerName: 'search-examine-provider', documentCount, healthStatus };
};

const indexedVariants = (index: UmbMockIndex, entity: UmbMockIndexedEntity) =>
	index.indexAlias === 'Umb_PublishedContent' ? entity.variants.filter(isPublished) : entity.variants;

const toSearchDocument = (
	index: UmbMockIndex,
	entity: UmbMockIndexedEntity,
	culture: string | null | undefined,
): SearchDocumentResponseModel => {
	const variants = indexedVariants(index, entity);
	const variant = (culture && variants.find((x) => x.culture === culture)) || variants[0];
	return {
		id: entity.id,
		objectType: index.objectType,
		name: variant?.name ?? null,
		icon: index.getIcon(entity) ?? null,
	};
};

export const handlers = [
	http.get(umbracoPath('/search/indexes'), () => {
		const items = mockIndexes.map(toIndexResponse);
		return HttpResponse.json<PagedIndexResponseModel>({ total: items.length, items });
	}),

	http.get(umbracoPath('/search/indexes/:indexAlias'), ({ params }) => {
		const index = getIndex(params.indexAlias as string);
		if (!index) return HttpResponse.json({ status: 404 }, { status: 404 });
		return HttpResponse.json<IndexResponseModel>(toIndexResponse(index));
	}),

	http.put(umbracoPath('/search/rebuild'), ({ request }) => {
		const index = getIndex(new URL(request.url).searchParams.get('indexAlias'));
		if (!index) return HttpResponse.json({ status: 404 }, { status: 404 });
		rebuildingIndexes.add(index.indexAlias);
		return new HttpResponse(null, { status: 200 });
	}),

	http.post<object, SearchRequestModel>(umbracoPath('/search/search'), async ({ request }) => {
		const searchParams = new URL(request.url).searchParams;
		const skip = Number(searchParams.get('skip')) || 0;
		const take = Number(searchParams.get('take')) || 100;
		const body = await request.json();

		const index = getIndex(body?.indexAlias);
		if (!index) return HttpResponse.json({ status: 404 }, { status: 404 });

		const result = index.find({ query: body.query ?? '', culture: body.culture, skip, take });

		return HttpResponse.json<SearchResultResponseModel>({
			total: result.total,
			documents: result.items.map((entity) => toSearchDocument(index, entity, body.culture)),
		});
	}),

	// The Examine provider serves its own document off a route of its own, outside the
	// Management API path, so it cannot go through `umbracoPath`.
	http.get('/umbraco/examine/api/v1/:indexAlias/document/:documentKey', ({ params }) => {
		const index = getIndex(params.indexAlias as string);
		const documentKey = String(params.documentKey);
		const entity = index?.find({ query: documentKey }).items[0];
		if (!index || !entity) return HttpResponse.json({ status: 404 }, { status: 404 });

		return HttpResponse.json({
			key: documentKey,
			documents: indexedVariants(index, entity).map((variant) => ({
				fields: [
					{ name: 'Sys_Culture', type: 'keywords', values: [variant.culture ?? 'none'] },
					{ name: 'Umb_Name', type: 'keywords', values: [variant.name] },
					{ name: 'Umb_Name', type: 'textsr1', values: [variant.name] },
					{ name: 'Umb_Id', type: 'keywords', values: [documentKey] },
				],
			})),
		});
	}),
];
