import type { UmbMockTemplateModel } from '../data/mock-data-set.types.js';
import { UmbEntityMockDbBase } from './utils/entity/entity-base.js';
import { UmbMockEntityTreeManager } from './utils/entity/entity-tree.manager.js';
import { UmbMockEntityItemManager } from './utils/entity/entity-item.manager.js';
import { UmbMockEntitySearchManager } from './utils/entity/entity-search.manager.js';
import { UmbMockTemplateDetailManager } from './template-detail.manager.js';
import { UmbMockTemplateQueryManager } from './template-query.manager.js';
import type {
	NamedEntityTreeItemResponseModel,
	TemplateItemResponseModel,
} from '@umbraco-cms/backoffice/external/backend-api';

class UmbTemplateMockDB extends UmbEntityMockDbBase<UmbMockTemplateModel> {
	tree = new UmbMockEntityTreeManager<UmbMockTemplateModel>(this, treeItemMapper);
	item = new UmbMockEntityItemManager<UmbMockTemplateModel>(this, itemMapper);
	search = new UmbMockEntitySearchManager<UmbMockTemplateModel>(this, (item) => [item.name]);
	detail = new UmbMockTemplateDetailManager(this);
	query = new UmbMockTemplateQueryManager();

	constructor(data: Array<UmbMockTemplateModel>) {
		super('template', data);
	}
}

const treeItemMapper = (model: UmbMockTemplateModel): Omit<NamedEntityTreeItemResponseModel, 'hasChildren'> => {
	return {
		name: model.name,
		id: model.id,
		parent: model.parent,
		flags: model.flags,
	};
};

const itemMapper = (item: UmbMockTemplateModel): TemplateItemResponseModel => {
	return {
		id: item.id,
		name: item.name,
		alias: item.alias,
		flags: item.flags,
	};
};

export const umbTemplateMockDb = new UmbTemplateMockDB([]);
