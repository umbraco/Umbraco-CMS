import { UMB_DOCUMENT_ENTITY_TYPE } from '../../entity.js';
import { UMB_DOCUMENT_PERMISSION_NOTIFICATIONS } from '../../permissions/constants.js';
import { manifests as repositoryManifests } from './repository/manifests.js';
import { manifests as modalManifests } from './modal/manifests.js';
import type { ManifestEntityAction } from '@umbraco-cms/backoffice/entity-action';
import { UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS } from '@umbraco-cms/backoffice/recycle-bin';
import { UMB_ENTITY_ACTION_GROUP_NOTIFICATIONS } from '@umbraco-cms/backoffice/entity-action';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

const actionManifests: Array<ManifestEntityAction> = [
	{
		type: 'entityAction',
		kind: 'default',
		alias: 'Umb.EntityAction.Document.Notifications',
		group: UMB_ENTITY_ACTION_GROUP_NOTIFICATIONS,
		name: 'Notifications',
		weight: 101,
		api: () => import('./document-notifications.action.js'),
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			icon: 'icon-megaphone',
			label: '#actions_notify',
			additionalOptions: true,
		},
		conditions: [
			{
				alias: UMB_PERMISSION_CONDITION_ALIAS,
				allOf: [UMB_DOCUMENT_PERMISSION_NOTIFICATIONS],
			},
			{
				alias: UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS,
			},
		],
	},
];

export const manifests = [...actionManifests, ...modalManifests, ...repositoryManifests];
