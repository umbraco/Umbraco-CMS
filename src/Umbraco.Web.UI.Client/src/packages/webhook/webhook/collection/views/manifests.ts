import { UMB_COLLECTION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/collection';

export const UMB_WEBHOOK_TABLE_COLLECTION_VIEW_ALIAS = 'Umb.CollectionView.Webhook.Table';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'collectionView',
		alias: UMB_WEBHOOK_TABLE_COLLECTION_VIEW_ALIAS,
		name: 'Webhook Table Collection View',
		js: () => import('./table/webhook-table-collection-view.element.js'),
		meta: {
			label: '#collection_tableViewLabel',
			icon: 'icon-table',
			pathName: 'table',
		},
		conditions: [
			{
				alias: UMB_COLLECTION_CONDITION_ALIAS,
				match: 'Umb.Collection.Webhook',
			},
		],
	},
];
