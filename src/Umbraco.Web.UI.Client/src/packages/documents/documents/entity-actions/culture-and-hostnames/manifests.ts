import { UMB_DOCUMENT_ENTITY_TYPE } from '../../entity.js';
import { UMB_DOCUMENT_PERMISSION_CULTURE_AND_HOSTNAMES } from '../../permissions/constants.js';
import { UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS } from '@umbraco-cms/backoffice/recycle-bin';
import { UMB_ENTITY_ACTION_GROUP_ROUTING } from '@umbraco-cms/backoffice/entity-action';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityAction',
		kind: 'default',
		alias: 'Umb.EntityAction.Document.CultureAndHostnames',
		group: UMB_ENTITY_ACTION_GROUP_ROUTING,
		name: 'Culture And Hostnames Document Entity Action',
		weight: 400,
		api: () => import('./culture-and-hostnames.action.js'),
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			icon: 'icon-home',
			label: '#actions_assigndomain',
			additionalOptions: true,
		},
		conditions: [
			{
				alias: UMB_PERMISSION_CONDITION_ALIAS,
				allOf: [UMB_DOCUMENT_PERMISSION_CULTURE_AND_HOSTNAMES],
			},
			{
				alias: UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS,
			},
		],
	},
	{
		type: 'modal',
		alias: 'Umb.Modal.CultureAndHostnames',
		name: 'Culture And Hostnames Modal',
		element: () => import('./modal/culture-and-hostnames-modal.element.js'),
	},
];
