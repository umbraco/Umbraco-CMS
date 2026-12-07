import { UMB_DOCUMENT_TYPE_ROOT_ENTITY_TYPE } from '../../entity.js';
import {
	UMB_DOCUMENT_TYPE_PERMISSION_CREATE,
	UMB_DOCUMENT_TYPE_PERMISSION_UPDATE,
} from '../../permissions/constants.js';
import { manifests as repositoryManifests } from './repository/manifests.js';
import { manifests as modalManifests } from './modal/manifests.js';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityAction',
		kind: 'default',
		alias: 'Umb.EntityAction.DocumentType.Import',
		name: 'Export Document Type Entity Action',
		forEntityTypes: [UMB_DOCUMENT_TYPE_ROOT_ENTITY_TYPE],
		api: () => import('./document-type-import.action.js'),
		meta: {
			icon: 'icon-page-up',
			label: '#actions_import',
			additionalOptions: true,
		},
		conditions: [
			{
				alias: UMB_PERMISSION_CONDITION_ALIAS,
				allOf: [UMB_DOCUMENT_TYPE_PERMISSION_CREATE, UMB_DOCUMENT_TYPE_PERMISSION_UPDATE],
			},
		],
	},
	...repositoryManifests,
	...modalManifests,
];
