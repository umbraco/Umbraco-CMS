import { UMB_DICTIONARY_ENTITY_TYPE, UMB_DICTIONARY_ROOT_ENTITY_TYPE } from '../entity.js';
import { UMB_DICTIONARY_DETAIL_REPOSITORY_ALIAS, UMB_DICTIONARY_ITEM_REPOSITORY_ALIAS } from '../repository/index.js';
import {
	UMB_DICTIONARY_ITEM_PERMISSION_CREATE,
	UMB_DICTIONARY_ITEM_PERMISSION_DELETE,
	UMB_DICTIONARY_ITEM_PERMISSION_UPDATE,
} from '../permissions/constants.js';
import { manifests as moveManifests } from './move-to/manifests.js';
import {
	UMB_ENTITY_ACTION_GROUP_CREATE,
	UMB_ENTITY_ACTION_GROUP_IMPORT_EXPORT,
} from '@umbraco-cms/backoffice/entity-action';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityAction',
		kind: 'default',
		alias: 'Umb.EntityAction.Dictionary.Create',
		group: UMB_ENTITY_ACTION_GROUP_CREATE,
		name: 'Create Dictionary Entity Action',
		weight: 1200,
		api: () => import('./create/create.action.js'),
		forEntityTypes: [UMB_DICTIONARY_ENTITY_TYPE, UMB_DICTIONARY_ROOT_ENTITY_TYPE],
		meta: {
			icon: 'icon-add',
			label: '#actions_createFor',
			additionalOptions: true,
		},
		conditions: [{ alias: UMB_PERMISSION_CONDITION_ALIAS, allOf: [UMB_DICTIONARY_ITEM_PERMISSION_CREATE] }],
	},
	{
		type: 'entityAction',
		kind: 'default',
		alias: 'Umb.EntityAction.Dictionary.Export',
		group: UMB_ENTITY_ACTION_GROUP_IMPORT_EXPORT,
		name: 'Export Dictionary Entity Action',
		weight: 400,
		api: () => import('./export/export.action.js'),
		forEntityTypes: [UMB_DICTIONARY_ENTITY_TYPE],
		meta: {
			icon: 'icon-download-alt',
			label: '#actions_export',
			additionalOptions: true,
		},
	},
	{
		type: 'entityAction',
		kind: 'default',
		alias: 'Umb.EntityAction.Dictionary.Import',
		group: UMB_ENTITY_ACTION_GROUP_IMPORT_EXPORT,
		name: 'Import Dictionary Entity Action',
		weight: 300,
		api: () => import('./import/import.action.js'),
		forEntityTypes: [UMB_DICTIONARY_ENTITY_TYPE, UMB_DICTIONARY_ROOT_ENTITY_TYPE],
		meta: {
			icon: 'icon-page-up',
			label: '#actions_import',
			additionalOptions: true,
		},
		conditions: [
			{
				alias: UMB_PERMISSION_CONDITION_ALIAS,
				allOf: [UMB_DICTIONARY_ITEM_PERMISSION_CREATE, UMB_DICTIONARY_ITEM_PERMISSION_UPDATE],
			},
		],
	},
	{
		type: 'entityAction',
		kind: 'delete',
		alias: 'Umb.EntityAction.Dictionary.Delete',
		name: 'Delete Dictionary Entity Action',
		forEntityTypes: [UMB_DICTIONARY_ENTITY_TYPE],
		meta: {
			itemRepositoryAlias: UMB_DICTIONARY_ITEM_REPOSITORY_ALIAS,
			detailRepositoryAlias: UMB_DICTIONARY_DETAIL_REPOSITORY_ALIAS,
		},
		conditions: [{ alias: UMB_PERMISSION_CONDITION_ALIAS, allOf: [UMB_DICTIONARY_ITEM_PERMISSION_DELETE] }],
	},
	{
		type: 'modal',
		alias: 'Umb.Modal.Dictionary.Export',
		name: 'Export Dictionary Modal',
		element: () => import('./export/export-dictionary-modal.element.js'),
	},
	{
		type: 'modal',
		alias: 'Umb.Modal.Dictionary.Import',
		name: 'Import Dictionary Modal',
		element: () => import('./import/import-dictionary-modal.element.js'),
	},
	...moveManifests,
];
