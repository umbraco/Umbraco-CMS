import type { UmbMockMediaTypeModel } from '../data/mock-data-set.types.js';
import { UmbEntityMockDbBase } from './utils/entity/entity-base.js';
import { UmbMockEntityFolderManager } from './utils/entity/entity-folder.manager.js';
import { UmbMockEntityTreeManager } from './utils/entity/entity-tree.manager.js';
import { UmbMockEntityItemManager } from './utils/entity/entity-item.manager.js';
import { UmbMockEntitySearchManager } from './utils/entity/entity-search.manager.js';
import { UmbMockEntityDetailManager } from './utils/entity/entity-detail.manager.js';
import { umbDataTypeMockDb } from './data-type.db.js';
import { pagedResult } from './utils/paged-result.js';
import { UmbId } from '@umbraco-cms/backoffice/id';
import type {
	AllowedMediaTypeItemResponseModel,
	AllowedMediaTypeModel,
	CreateFolderRequestModel,
	CreateMediaTypeRequestModel,
	GetItemMediaTypeAllowedResponse,
	MediaTypeItemResponseModel,
	MediaTypeResponseModel,
	MediaTypeSortModel,
	MediaTypeTreeItemResponseModel,
	PagedAllowedMediaTypeModel,
	ReferenceByIdModel,
} from '@umbraco-cms/backoffice/external/backend-api';

class UmbMediaTypeMockDB extends UmbEntityMockDbBase<UmbMockMediaTypeModel> {
	tree = new UmbMockEntityTreeManager<UmbMockMediaTypeModel>(this, (item) => mediaTypeTreeItemMapper(item, this));
	folder = new UmbMockEntityFolderManager<UmbMockMediaTypeModel>(this, createMockMediaTypeFolderMapper);
	item = new UmbMockEntityItemManager<UmbMockMediaTypeModel>(this, mediaTypeItemMapper);
	search = new UmbMockEntitySearchManager<UmbMockMediaTypeModel>(this, (item) => [item.name]);
	detail = new UmbMockEntityDetailManager<UmbMockMediaTypeModel>(
		this,
		createMockMediaTypeMapper,
		mediaTypeDetailMapper,
	);

	constructor(data: Array<UmbMockMediaTypeModel>) {
		super('mediaType', data);
	}

	getAllowedChildren(id: string, skip = 0, take = 100): PagedAllowedMediaTypeModel {
		const mediaType = this.detail.read(id);
		const allowedMediaTypes = mediaType.allowedMediaTypes.map((sortModel: MediaTypeSortModel) =>
			this.detail.read(sortModel.mediaType.id),
		);
		const mappedItems = allowedMediaTypes.map((item: UmbMockMediaTypeModel) => allowedMediaTypeMapper(item));
		return pagedResult(mappedItems, skip, take);
	}

	getAllowedAtRoot(skip = 0, take = 100): PagedAllowedMediaTypeModel {
		const mockItems = this.data.filter((item) => item.allowedAsRoot);
		const mappedItems = mockItems.map((item) => allowedMediaTypeMapper(item));
		return pagedResult(mappedItems, skip, take);
	}

	getAllowedParents(id: string) {
		const allowedParentIds = this.data
			.filter((item) => item.allowedMediaTypes?.some((allowed: MediaTypeSortModel) => allowed.mediaType.id === id))
			.map((item) => allowedParentMediaTypeMapper(item));
		return { allowedParentIds };
	}

	getAllowedByFileExtension(fileExtension: string, skip = 0, take = 100): GetItemMediaTypeAllowedResponse {
		const allowedTypes = this.data.filter((field) => {
			const allProperties = field.properties.flat();

			const fileUploadType = allProperties.find((prop) => prop.alias === 'umbracoFile' || prop.alias === 'mediaPicker');
			if (!fileUploadType) return false;

			const dataType = umbDataTypeMockDb.read(fileUploadType.dataType.id);
			if (dataType?.editorAlias !== 'Umbraco.UploadField') return false;

			const allowedFileExtensions = dataType.values.find((value) => value.alias === 'fileExtensions')?.value;
			if (!allowedFileExtensions || !Array.isArray(allowedFileExtensions)) return false;

			return allowedFileExtensions.includes(fileExtension);
		});

		const mappedTypes = allowedTypes.map((item) => allowedExtensionMediaTypeItemMapper(item, true));
		const paged = pagedResult(mappedTypes, skip, take);
		return allowedExtensionMediaTypeMapper(paged.items, paged.total);
	}
}

const createMockMediaTypeFolderMapper = (request: CreateFolderRequestModel): UmbMockMediaTypeModel => {
	return {
		name: request.name,
		id: request.id ? request.id : UmbId.new(),
		parent: request.parent,
		description: '',
		alias: '',
		icon: '',
		properties: [],
		containers: [],
		allowedAsRoot: false,
		allowedInLibrary: false,
		variesByCulture: false,
		variesBySegment: false,
		isElement: false,
		allowedMediaTypes: [],
		compositions: [],
		isFolder: true,
		collection: null,
		isDeletable: false,
		aliasCanBeChanged: false,
		flags: [],
		noAccess: false,
	};
};

const createMockMediaTypeMapper = (request: CreateMediaTypeRequestModel): UmbMockMediaTypeModel => {
	return {
		name: request.name,
		id: request.id ? request.id : UmbId.new(),
		description: request.description,
		alias: request.alias,
		icon: request.icon,
		properties: request.properties,
		containers: request.containers,
		allowedAsRoot: request.allowedAsRoot,
		allowedInLibrary: request.allowedInLibrary,
		variesByCulture: request.variesByCulture,
		variesBySegment: request.variesBySegment,
		isElement: request.isElement,
		allowedMediaTypes: request.allowedMediaTypes,
		compositions: request.compositions,
		parent: request.parent ? { id: request.parent.id } : null,
		isFolder: false,
		collection: null,
		isDeletable: false,
		aliasCanBeChanged: false,
		flags: [],
		noAccess: false,
	};
};

const mediaTypeDetailMapper = (item: UmbMockMediaTypeModel): MediaTypeResponseModel => {
	return {
		name: item.name,
		id: item.id,
		description: item.description,
		alias: item.alias,
		icon: item.icon,
		properties: item.properties,
		containers: item.containers,
		allowedAsRoot: item.allowedAsRoot,
		allowedInLibrary: false,
		variesByCulture: item.variesByCulture,
		variesBySegment: item.variesBySegment,
		isElement: item.isElement,
		allowedMediaTypes: item.allowedMediaTypes,
		compositions: item.compositions,
		collection: item.collection,
		isDeletable: item.isDeletable,
		aliasCanBeChanged: item.aliasCanBeChanged,
	};
};

const mediaTypeTreeItemMapper = (
	item: UmbMockMediaTypeModel,
	db: UmbMediaTypeMockDB,
): Omit<MediaTypeTreeItemResponseModel, 'hasChildren'> => {
	return {
		name: item.name,
		id: item.id,
		parent: item.parent,
		parentIsFolder: item.parent ? (db.read(item.parent.id)?.isFolder ?? false) : false,
		isFolder: item.isFolder,
		icon: item.icon,
		isDeletable: item.isDeletable,
		flags: item.flags,
		noAccess: item.noAccess,
	};
};

const mediaTypeItemMapper = (item: UmbMockMediaTypeModel): MediaTypeItemResponseModel => {
	return {
		id: item.id,
		name: item.name,
		icon: item.icon,
		flags: item.flags,
	};
};

const allowedMediaTypeMapper = (item: UmbMockMediaTypeModel): AllowedMediaTypeModel => {
	return {
		id: item.id,
		name: item.name,
		description: item.description,
		icon: item.icon,
	};
};

const allowedParentMediaTypeMapper = (item: UmbMockMediaTypeModel): ReferenceByIdModel => {
	return {
		id: item.id,
	};
};

const allowedExtensionMediaTypeItemMapper = (
	item: UmbMockMediaTypeModel,
	matchedFileExtension: boolean,
): AllowedMediaTypeItemResponseModel => {
	return {
		id: item.id,
		name: item.name,
		icon: item.icon,
		flags: item.flags,
		matchedFileExtension,
	};
};

const allowedExtensionMediaTypeMapper = (
	items: Array<AllowedMediaTypeItemResponseModel>,
	total: number,
): GetItemMediaTypeAllowedResponse => {
	return {
		items,
		total,
	};
};

export const umbMediaTypeMockDb = new UmbMediaTypeMockDB([]);
