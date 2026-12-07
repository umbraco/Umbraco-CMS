import { UMB_DICTIONARY_ROOT_ENTITY_TYPE } from '../../entity.js';
import { UMB_DICTIONARY_FOLDER_ENTITY_TYPE } from '../../tree/folder/entity.js';
import { manifests as folderManifests } from './folder/manifests.js';
import type { UmbExtensionManifestKind } from '@umbraco-cms/backoffice/extension-registry';

export const manifests: Array<UmbExtensionManifest | UmbExtensionManifestKind> = [
	{
		type: 'entityAction',
		kind: 'create',
		alias: 'Umb.EntityAction.Dictionary.Create',
		name: 'Create Dictionary Entity Action',
		weight: 1200,
		forEntityTypes: [UMB_DICTIONARY_ROOT_ENTITY_TYPE, UMB_DICTIONARY_FOLDER_ENTITY_TYPE],
		meta: {
			icon: 'icon-add',
			label: '#actions_createFor',
			additionalOptions: true,
			headline: '#create_createUnder #treeHeaders_dictionary',
		},
	},
	{
		type: 'entityCreateOptionAction',
		alias: 'Umb.EntityCreateOptionAction.Dictionary.Default',
		name: 'Default Dictionary Entity Create Option Action',
		weight: 100,
		api: () => import('./default/default-dictionary-create-option-action.js'),
		forEntityTypes: [UMB_DICTIONARY_ROOT_ENTITY_TYPE, UMB_DICTIONARY_FOLDER_ENTITY_TYPE],
		meta: {
			icon: 'icon-book-alt',
			label: '#create_dictionaryItem',
			description: '#create_dictionaryItemDescription',
			additionalOptions: true,
		},
	},
	...folderManifests,
];
