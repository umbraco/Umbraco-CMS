import { queryFilter } from '../utils.js';
import type { UmbMockDataTypeModel } from '../data/mock-data-set.types.js';
import { umbMockManager } from '../mock-manager.js';
import { UmbEntityMockDbBase } from './utils/entity/entity-base.js';
import { UmbMockEntityFolderManager } from './utils/entity/entity-folder.manager.js';
import { UmbMockEntityTreeManager } from './utils/entity/entity-tree.manager.js';
import { UmbMockEntityItemManager } from './utils/entity/entity-item.manager.js';
import { UmbMockEntitySearchManager } from './utils/entity/entity-search.manager.js';
import { UmbMockEntityDetailManager } from './utils/entity/entity-detail.manager.js';
import { UmbId } from '@umbraco-cms/backoffice/id';
import {
	DataTypeChangeModeModel,
	type CreateDataTypeRequestModel,
	type CreateFolderRequestModel,
	type DataTypeItemResponseModel,
	type DataTypeResponseModel,
	type DataTypeTreeItemResponseModel,
	type DatatypeConfigurationResponseModel,
	type PagedDataTypeItemResponseModel,
} from '@umbraco-cms/backoffice/external/backend-api';

const defaultConfiguration: DatatypeConfigurationResponseModel = {
	canBeChanged: DataTypeChangeModeModel.TRUE,
	documentListViewId: 'c0808dd3-8133-4e4b-8ce8-e2bea84a96a4',
	mediaListViewId: '3a0156c4-3b8c-4803-bdc1-6871faa83fff',
	offerDeprecatedPropertyEditors: true,
};

export interface UmbDataTypeFilterOptions {
	skip: number;
	take: number;
	orderBy: string;
	orderDirection: string;
	editorUiAlias?: string;
	name?: string;
}

const editorUiAliasFilter = (filterOptions: UmbDataTypeFilterOptions, item: UmbMockDataTypeModel) =>
	!filterOptions.editorUiAlias || item.editorUiAlias === filterOptions.editorUiAlias;

const nameFilter = (filterOptions: UmbDataTypeFilterOptions, item: UmbMockDataTypeModel) =>
	queryFilter(filterOptions.name ?? '', item.name);

class UmbDataTypeMockDB extends UmbEntityMockDbBase<UmbMockDataTypeModel> {
	tree = new UmbMockEntityTreeManager<UmbMockDataTypeModel>(this, (item) => treeItemMapper(item, this));
	folder = new UmbMockEntityFolderManager<UmbMockDataTypeModel>(this, createFolderMockMapper);
	item = new UmbMockEntityItemManager<UmbMockDataTypeModel>(this, itemResponseMapper);
	search = new UmbMockEntitySearchManager<UmbMockDataTypeModel>(this, (item) => [item.name]);
	detail = new UmbMockEntityDetailManager<UmbMockDataTypeModel>(this, createDetailMockMapper, detailResponseMapper);

	constructor(data: Array<UmbMockDataTypeModel>) {
		super('dataType', data);
	}

	filter(options: UmbDataTypeFilterOptions): PagedDataTypeItemResponseModel {
		const allItems = this.getAll();

		const filterOptions: UmbDataTypeFilterOptions = {
			skip: options.skip || 0,
			take: options.take || 25,
			orderBy: options.orderBy || 'name',
			orderDirection: options.orderDirection || 'asc',
			editorUiAlias: options.editorUiAlias,
			name: options.name,
		};

		const filteredItems = allItems.filter(
			(item) => !item.isFolder && editorUiAliasFilter(filterOptions, item) && nameFilter(filterOptions, item),
		);
		const totalItems = filteredItems.length;

		const paginatedItems = filteredItems.slice(filterOptions.skip, filterOptions.skip + filterOptions.take);

		return { total: totalItems, items: paginatedItems };
	}

	getConfiguration(): DatatypeConfigurationResponseModel {
		return umbMockManager.getDataSet().dataTypeConfiguration ?? defaultConfiguration;
	}
}

const treeItemMapper = (
	model: UmbMockDataTypeModel,
	db: UmbDataTypeMockDB,
): Omit<DataTypeTreeItemResponseModel, 'hasChildren'> => {
	return {
		name: model.name,
		id: model.id,
		parent: model.parent,
		parentIsFolder: model.parent ? (db.read(model.parent.id)?.isFolder ?? false) : false,
		isFolder: model.isFolder,
		editorUiAlias: model.editorUiAlias,
		isDeletable: model.isDeletable,
		flags: model.flags,
		noAccess: model.noAccess,
	};
};

const createFolderMockMapper = (request: CreateFolderRequestModel): UmbMockDataTypeModel => {
	return {
		name: request.name,
		id: request.id ? request.id : UmbId.new(),
		parent: request.parent,
		isFolder: true,
		editorAlias: '',
		editorUiAlias: '',
		isDeletable: true,
		canIgnoreStartNodes: false,
		values: [],
		flags: [],
		noAccess: false,
	};
};

const createDetailMockMapper = (request: CreateDataTypeRequestModel): UmbMockDataTypeModel => {
	return {
		id: request.id ? request.id : UmbId.new(),
		parent: request.parent,
		name: request.name,
		editorAlias: request.editorAlias,
		editorUiAlias: request.editorUiAlias,
		values: request.values,
		canIgnoreStartNodes: false,
		isFolder: false,
		isDeletable: true,
		flags: [],
		noAccess: false,
	};
};

const detailResponseMapper = (item: UmbMockDataTypeModel): DataTypeResponseModel => {
	return {
		id: item.id,
		name: item.name,
		editorAlias: item.editorAlias,
		editorUiAlias: item.editorUiAlias,
		values: item.values,
		isDeletable: item.isDeletable,
		canIgnoreStartNodes: item.canIgnoreStartNodes,
	};
};

const itemResponseMapper = (item: UmbMockDataTypeModel): DataTypeItemResponseModel => {
	return {
		id: item.id,
		name: item.name,
		editorAlias: item.editorAlias,
		editorUiAlias: item.editorUiAlias,
		isDeletable: item.isDeletable,
		flags: item.flags,
	};
};

export const umbDataTypeMockDb = new UmbDataTypeMockDB([]);
