import { UMB_ELEMENT_ENTITY_TYPE } from '../../../entity.js';
import { UmbElementPublishManifestEntityActionMeta } from './constants.js';
import { UMB_ELEMENT_PERMISSION_PUBLISH } from '../../../permissions/constants.js';
import { UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS } from '@umbraco-cms/backoffice/recycle-bin';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityAction',
		kind: 'contentPublish',
		alias: 'Umb.EntityAction.Element.Publish',
		name: 'Publish Element Entity Action',
		weight: 510,
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		meta: UmbElementPublishManifestEntityActionMeta,
		conditions: [
			{
				alias: UMB_PERMISSION_CONDITION_ALIAS,
				allOf: [UMB_ELEMENT_PERMISSION_PUBLISH],
			},
			{
				alias: UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS,
			},
		],
	},
];
