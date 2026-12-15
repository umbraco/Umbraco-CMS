import type { UmbMockDictionaryModel } from '../data/mock-data-set.types.js';
import { UmbMockEntityTreeManager } from './utils/entity/entity-tree.manager.js';
import { UmbMockEntityItemManager } from './utils/entity/entity-item.manager.js';
import { UmbMockEntityDetailManager } from './utils/entity/entity-detail.manager.js';
import { UmbEntityMockDbBase } from './utils/entity/entity-base.js';
import type {
	NamedEntityTreeItemResponseModel,
	CreateDictionaryItemRequestModel,
	DictionaryItemResponseModel,
	DictionaryItemItemResponseModel,
	PagedDictionaryOverviewResponseModel,
	DictionaryOverviewResponseModel,
} from '@umbraco-cms/backoffice/external/backend-api';
import { UmbId } from '@umbraco-cms/backoffice/id';

export class UmbDictionaryMockDB extends UmbEntityMockDbBase<UmbMockDictionaryModel> {
	tree = new UmbMockEntityTreeManager<UmbMockDictionaryModel>(this, treeItemMapper);
	item = new UmbMockEntityItemManager<UmbMockDictionaryModel>(this, itemMapper);
	detail = new UmbMockEntityDetailManager<UmbMockDictionaryModel>(this, createMockMapper, detailResponseMapper);

	constructor(data: Array<UmbMockDictionaryModel>) {
		super('dictionary', data);
	}

	getOverview({
		filter,
		skip = 0,
		take = 100,
	}: { filter?: string; skip?: number; take?: number } = {}): PagedDictionaryOverviewResponseModel {
		const filterLower = filter?.toLowerCase();
		const all = this.getAll().filter((item) => !filterLower || item.name.toLowerCase().includes(filterLower));
		const items: Array<DictionaryOverviewResponseModel> = all.slice(skip, skip + take).map((item) => {
			return {
				name: item.name,
				id: item.id,
				translatedIsoCodes: item.translatedIsoCodes,
				parent: item.parent,
			};
		});

		return { items, total: all.length };
	}
}

const treeItemMapper = (model: UmbMockDictionaryModel): Omit<NamedEntityTreeItemResponseModel, 'hasChildren'> => {
	return {
		name: model.name,
		id: model.id,
		parent: model.parent,
		flags: model.flags,
	};
};

const createMockMapper = (request: CreateDictionaryItemRequestModel): UmbMockDictionaryModel => {
	return {
		name: request.name,
		id: request.id ? request.id : UmbId.new(),
		parent: request.parent,
		translations: request.translations,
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
