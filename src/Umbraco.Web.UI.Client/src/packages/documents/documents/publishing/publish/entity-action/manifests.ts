import { UMB_DOCUMENT_ENTITY_TYPE } from '../../../entity.js';
import { UMB_DOCUMENT_PERMISSION_PUBLISH } from '../../../permissions/constants.js';
import { UmbDocumentPublishManifestEntityActionMeta } from './constants.js';
import { UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS } from '@umbraco-cms/backoffice/recycle-bin';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityAction',
		kind: 'contentPublish',
		alias: 'Umb.EntityAction.Document.Publish',
		name: 'Publish Document Entity Action',
		weight: 600,
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: UmbDocumentPublishManifestEntityActionMeta,
		conditions: [
			{
				alias: UMB_PERMISSION_CONDITION_ALIAS,
				allOf: [UMB_DOCUMENT_PERMISSION_PUBLISH],
			},
			{
				alias: UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS,
			},
		],
	},
];
