import type { UmbMockElementModel } from '../data/mock-data-set.types.js';
import { UmbMockEntityTreeManager } from './utils/entity/entity-tree.manager.js';
import { UmbMockEntityItemManager } from './utils/entity/entity-item.manager.js';
import { UmbMockContentSearchManager } from './utils/entity/content-search.manager.js';
import { UmbMockEntityDetailManager } from './utils/entity/entity-detail.manager.js';
import { UmbMockEntityFolderManager } from './utils/entity/entity-folder.manager.js';
import { UmbEntityMockDbBase } from './utils/entity/entity-base.js';
import { UmbEntityRecycleBin } from './utils/entity/entity-recycle-bin.js';
import { UmbMockElementPublishingManager } from './element-publishing.manager.js';
import { umbMockManager } from '../mock-manager.js';
import { umbDocumentTypeMockDb } from './document-type.db.js';
import { UmbElementVariantState } from '@umbraco-cms/backoffice/element';
import { UmbId } from '@umbraco-cms/backoffice/id';
import type {
	CreateElementRequestModel,
	CreateFolderRequestModel,
	ElementConfigurationResponseModel,
	ElementItemResponseModel,
	ElementResponseModel,
	ElementTreeItemResponseModel,
	ElementValueResponseModel,
	ElementRecycleBinItemResponseModel,
} from '@umbraco-cms/backoffice/external/backend-api';

const defaultConfiguration: ElementConfigurationResponseModel = {
	disableDeleteWhenReferenced: true,
	disableUnpublishWhenReferenced: true,
};

export class UmbElementMockDB extends UmbEntityMockDbBase<UmbMockElementModel> {
	tree = new UmbMockEntityTreeManager<UmbMockElementModel>(this, (item) => treeItemMapper(item, this));
	item = new UmbMockEntityItemManager<UmbMockElementModel>(this, itemMapper);
	search = new UmbMockContentSearchManager<UmbMockElementModel>(this, {
		getContentTypeId: (item) => item.documentType?.id,
	});
	detail = new UmbMockEntityDetailManager<UmbMockElementModel>(this, createMockElementMapper, detailResponseMapper);
	folder = new UmbMockEntityFolderManager<UmbMockElementModel>(this, createMockElementFolderMapper);
	recycleBin = new UmbEntityRecycleBin<UmbMockElementModel>(this, recycleBinItemMapper);
	publishing = new UmbMockElementPublishingManager(this);

	constructor(data: Array<UmbMockElementModel>) {
		super('element', data);
	}

	getConfiguration(): ElementConfigurationResponseModel {
		return umbMockManager.getDataSet().elementConfiguration ?? defaultConfiguration;
	}
}

/** An element can outlive its element type, so a missing type gives a reference without an icon instead of failing. */
export const elementTypeReference = (id: string) => {
	const documentType = umbDocumentTypeMockDb.read(id);
	return { id, icon: documentType?.icon ?? '', collection: documentType?.collection };
};

const treeItemMapper = (
	model: UmbMockElementModel,
	db: UmbElementMockDB,
): Omit<ElementTreeItemResponseModel, 'hasChildren'> => {
	return {
		id: model.id,
		parent: model.parent,
		parentIsFolder: model.parent ? (db.read(model.parent.id)?.isFolder ?? false) : false,
		flags: model.flags,
		name: model.name,
		isFolder: model.isFolder,
		createDate: model.createDate,
		documentType: model.documentType ? elementTypeReference(model.documentType.id) : null,
		variants: model.variants,
		noAccess: model.noAccess,
	};
};

const recycleBinItemMapper = (model: UmbMockElementModel): ElementRecycleBinItemResponseModel => {
	return {
		id: model.id,
		createDate: model.createDate,
		hasChildren: umbElementMockDb.tree.hasChildren(model.id),
		parent: model.parent ? { id: model.parent.id } : null,
		documentType: model.documentType ? elementTypeReference(model.documentType.id) : null,
		variants: model.variants,
		isFolder: model.isFolder,
		name: model.name,
	};
};

const createMockElementMapper = (request: CreateElementRequestModel): UmbMockElementModel => {
	const now = new Date().toISOString();

	return {
		documentType: { id: request.documentType.id },
		id: request.id ? request.id : UmbId.new(),
		createDate: now,
		isTrashed: false,
		isFolder: false,
		name: request.variants[0]?.name || 'Untitled Element',
		parent: request.parent,
		values: request.values as ElementValueResponseModel[],
		variants: request.variants.map((variantRequest) => {
			return {
				culture: variantRequest.culture,
				name: variantRequest.name,
				createDate: now,
				updateDate: now,
				state: UmbElementVariantState.DRAFT,
				publishDate: null,
				id: UmbId.new(),
				flags: [],
			};
		}),
		flags: [],
		noAccess: false,
	};
};

const createMockElementFolderMapper = (request: CreateFolderRequestModel): UmbMockElementModel => {
	const now = new Date().toISOString();

	return {
		documentType: null,
		id: request.id ? request.id : UmbId.new(),
		createDate: now,
		isTrashed: false,
		isFolder: true,
		name: request.name,
		parent: request.parent,
		values: [],
		variants: [],
		flags: [],
		noAccess: false,
	};
};

const detailResponseMapper = (model: UmbMockElementModel): ElementResponseModel => {
	return {
		documentType: elementTypeReference(model.documentType!.id),
		id: model.id,
		isTrashed: model.isTrashed,
		values: model.values,
		variants: model.variants.map((v) => ({
			culture: v.culture,
			name: v.name,
			createDate: model.createDate,
			updateDate: model.createDate,
			state: v.state,
			publishDate: null,
			scheduledPublishDate: null,
			scheduledUnpublishDate: null,
			id: v.id,
			flags: v.flags ?? [],
		})),
		flags: model.flags,
	};
};

const itemMapper = (model: UmbMockElementModel): ElementItemResponseModel => {
	return {
		documentType: elementTypeReference(model.documentType!.id),
		hasChildren: umbElementMockDb.tree.hasChildren(model.id),
		id: model.id,
		isTrashed: model.isTrashed,
		parent: model.parent,
		variants: model.variants,
		flags: model.flags,
	};
};

export const umbElementMockDb = new UmbElementMockDB([]);
