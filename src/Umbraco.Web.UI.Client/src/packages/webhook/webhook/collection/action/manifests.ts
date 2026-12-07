import { UMB_WEBHOOK_PERMISSION_CREATE } from '../../permissions/constants.js';
import { UMB_COLLECTION_ALIAS_CONDITION } from '@umbraco-cms/backoffice/collection';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'collectionAction',
		kind: 'button',
		name: 'Create Webhook Collection Action',
		alias: 'Umb.CollectionAction.Webhook.Create',
		weight: 200,
		meta: {
			label: '#general_create',
			href: 'section/settings/workspace/webhook/create',
		},
		conditions: [
			{ alias: UMB_PERMISSION_CONDITION_ALIAS, allOf: [UMB_WEBHOOK_PERMISSION_CREATE] },
			{
				alias: UMB_COLLECTION_ALIAS_CONDITION,
				match: 'Umb.Collection.Webhook',
			},
		],
	},
];
