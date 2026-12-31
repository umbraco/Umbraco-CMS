import { UMB_ELEMENT_ENTITY_TYPE } from '../../../entity.js';
import { UmbElementUnpublishManifestEntityActionMeta } from './constants.js';
import { UMB_ELEMENT_PERMISSION_UNPUBLISH } from '../../../permissions/constants.js';
import { UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS } from '@umbraco-cms/backoffice/recycle-bin';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityAction',
		kind: 'contentUnpublish',
		alias: 'Umb.EntityAction.Element.Unpublish',
		name: 'Unpublish Element Entity Action',
		weight: 500,
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		meta: UmbElementUnpublishManifestEntityActionMeta,
		conditions: [
			{
				alias: UMB_PERMISSION_CONDITION_ALIAS,
				allOf: [UMB_ELEMENT_PERMISSION_UNPUBLISH],
			},
			{
				alias: UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS,
			},
		],
	},
];
