import { UMB_DOCUMENT_TYPE_ENTITY_TYPE, UMB_DOCUMENT_TYPE_ROOT_ENTITY_TYPE } from '../../entity.js';
import { UMB_DOCUMENT_TYPE_FOLDER_ENTITY_TYPE } from '../../tree/index.js';
import { UMB_DOCUMENT_TYPE_PERMISSION_CREATE } from '../../permissions/constants.js';
import { manifests as folderManifests } from './folder/manifests.js';
import type { UmbExtensionManifestKind } from '@umbraco-cms/backoffice/extension-registry';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';
import { UMB_TEMPLATE_PERMISSION_CREATE } from '@umbraco-cms/backoffice/template';

export const manifests: Array<UmbExtensionManifest | UmbExtensionManifestKind> = [
	{
		type: 'entityAction',
		kind: 'create',
		alias: 'Umb.EntityAction.DocumentType.Create',
		name: 'Create Document Type Entity Action',
		weight: 1200,
		forEntityTypes: [
			UMB_DOCUMENT_TYPE_ENTITY_TYPE,
			UMB_DOCUMENT_TYPE_ROOT_ENTITY_TYPE,
			UMB_DOCUMENT_TYPE_FOLDER_ENTITY_TYPE,
		],
		meta: {
			icon: 'icon-add',
			label: '#actions_createFor',
			additionalOptions: true,
			headline: '#create_createUnder #treeHeaders_documentTypes',
		},
		conditions: [{ alias: UMB_PERMISSION_CONDITION_ALIAS, allOf: [UMB_DOCUMENT_TYPE_PERMISSION_CREATE] }],
	},
	{
		type: 'entityCreateOptionAction',
		alias: 'Umb.EntityCreateOptionAction.DocumentType.Default',
		name: 'Default Document Type Entity Create Option Action',
		weight: 100,
		api: () => import('./default/default-document-type-create-option-action.js'),
		forEntityTypes: [
			UMB_DOCUMENT_TYPE_ENTITY_TYPE,
			UMB_DOCUMENT_TYPE_ROOT_ENTITY_TYPE,
			UMB_DOCUMENT_TYPE_FOLDER_ENTITY_TYPE,
		],
		meta: {
			icon: 'icon-document',
			label: '#create_documentType',
			description: '#create_documentTypeDescription',
			additionalOptions: true,
		},
	},
	{
		type: 'entityCreateOptionAction',
		alias: 'Umb.EntityCreateOptionAction.DocumentType.DocumentWithTemplate',
		name: 'Document Type with Template Document Type Entity Create Option Action',
		weight: 90,
		api: () => import('./template/document-type-with-template-create-option-action.js'),
		forEntityTypes: [
			UMB_DOCUMENT_TYPE_ENTITY_TYPE,
			UMB_DOCUMENT_TYPE_ROOT_ENTITY_TYPE,
			UMB_DOCUMENT_TYPE_FOLDER_ENTITY_TYPE,
		],
		meta: {
			icon: 'icon-document-html',
			label: '#create_documentTypeWithTemplate',
			description: '#create_documentTypeWithTemplateDescription',
			additionalOptions: true,
		},
		conditions: [{ alias: UMB_PERMISSION_CONDITION_ALIAS, allOf: [UMB_TEMPLATE_PERMISSION_CREATE] }],
	},
	{
		type: 'entityCreateOptionAction',
		alias: 'Umb.EntityCreateOptionAction.DocumentType.ElementType',
		name: 'Element Type Document Type Entity Create Option Action',
		weight: 80,
		api: () => import('./element/element-type-create-option-action.js'),
		forEntityTypes: [
			UMB_DOCUMENT_TYPE_ENTITY_TYPE,
			UMB_DOCUMENT_TYPE_ROOT_ENTITY_TYPE,
			UMB_DOCUMENT_TYPE_FOLDER_ENTITY_TYPE,
		],
		meta: {
			icon: 'icon-plugin',
			label: '#create_elementType',
			description: '#create_elementTypeDescription',
			additionalOptions: true,
		},
	},
	...folderManifests,
];
