import type { UmbMockDictionaryModel } from '../data/mock-data-set.types.js';
import { UmbMockEntityTreeManager } from './utils/entity/entity-tree.manager.js';
import { UmbMockEntityItemManager } from './utils/entity/entity-item.manager.js';
import { UmbMockEntityDetailManager } from './utils/entity/entity-detail.manager.js';
import { UmbEntityMockDbBase } from './utils/entity/entity-base.js';
import type {
	CreateDictionaryItemRequestModel,
	CreateFolderRequestModel,
	DictionaryItemResponseModel,
	DictionaryItemItemResponseModel,
	DictionaryTreeItemResponseModel,
	FolderResponseModel,
	PagedDictionaryOverviewResponseModel,
	DictionaryOverviewResponseModel,
	UpdateFolderResponseModel,
} from '@umbraco-cms/backoffice/external/backend-api';
import { UmbId } from '@umbraco-cms/backoffice/id';

export class UmbDictionaryMockDB extends UmbEntityMockDbBase<UmbMockDictionaryModel> {
	tree = new UmbMockEntityTreeManager<UmbMockDictionaryModel>(this, (model) => this.#treeItemMapper(model));
	item = new UmbMockEntityItemManager<UmbMockDictionaryModel>(this, itemMapper);
	detail = new UmbMockEntityDetailManager<UmbMockDictionaryModel>(this, createMockMapper, detailResponseMapper);

	constructor(data: Array<UmbMockDictionaryModel>) {
		super('dictionary', data);
	}

	getOverview(): PagedDictionaryOverviewResponseModel {
		const all = this.getAll().filter((item) => !item.isFolder);
		const items: Array<DictionaryOverviewResponseModel> = all.map((item) => {
			return {
				name: item.name,
				id: item.id,
				translatedIsoCodes: item.translatedIsoCodes,
				parent: item.parent,
			};
		});

		return { items, total: all.length };
	}

	createFolder(request: CreateFolderRequestModel): string {
		const folder: UmbMockDictionaryModel = {
			name: request.name,
			id: request.id ? request.id : UmbId.new(),
			parent: request.parent,
			translations: [],
			hasChildren: false,
			translatedIsoCodes: [],
			flags: [],
			isFolder: true,
		};
		this.create(folder);
		return folder.id;
	}

	readFolder(id: string): FolderResponseModel | undefined {
		const folder = this.read(id);
		return folder?.isFolder ? { id: folder.id, name: folder.name, isTrashed: false } : undefined;
	}

	updateFolder(id: string, request: UpdateFolderResponseModel) {
		const folder = this.read(id);
		if (!folder?.isFolder) return;
		this.update(id, { ...folder, name: request.name });
	}

	deleteFolder(id: string) {
		if (this.read(id)?.isFolder) {
			this.delete(id);
		}
	}

	#treeItemMapper(model: UmbMockDictionaryModel): DictionaryTreeItemResponseModel {
		return {
			name: model.name,
			id: model.id,
			parent: model.parent,
			parentIsFolder: model.parent ? (this.read(model.parent.id)?.isFolder ?? false) : false,
			isFolder: model.isFolder ?? false,
			noAccess: false,
			hasChildren: model.hasChildren,
			flags: model.flags,
		};
	}
}

const createMockMapper = (request: CreateDictionaryItemRequestModel): UmbMockDictionaryModel => {
	return {
		name: request.name,
		id: request.id ? request.id : UmbId.new(),
		parent: request.parent,
		translations: request.translations,
		hasChildren: false,
		translatedIsoCodes: [],
		flags: [],
	};
};

const detailResponseMapper = (model: UmbMockDictionaryModel): DictionaryItemResponseModel => {
	return {
		name: model.name,
		id: model.id,
		translations: model.translations,
	};
};

const itemMapper = (model: UmbMockDictionaryModel): DictionaryItemItemResponseModel => {
	return {
		name: model.name,
		id: model.id,
		flags: model.flags,
	};
};

export const umbDictionaryMockDb = new UmbDictionaryMockDB([]);
