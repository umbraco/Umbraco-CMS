import { UMB_DICTIONARY_FOLDER_ENTITY_TYPE } from '../../entity.js';
import { manifests as repositoryManifests } from './repository/manifests.js';
import { UMB_ENTITY_ACTION_GROUP_IMPORT_EXPORT } from '@umbraco-cms/backoffice/entity-action';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityAction',
		kind: 'default',
		alias: 'Umb.EntityAction.Dictionary.Folder.Export',
		group: UMB_ENTITY_ACTION_GROUP_IMPORT_EXPORT,
		name: 'Export Dictionary Folder Entity Action',
		weight: 400,
		api: () => import('./export.action.js'),
		forEntityTypes: [UMB_DICTIONARY_FOLDER_ENTITY_TYPE],
		meta: {
			icon: 'icon-download-alt',
			label: '#actions_export',
			additionalOptions: true,
		},
	},
	...repositoryManifests,
];
