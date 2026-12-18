import {
	UMB_DICTIONARY_ITEM_PERMISSION_CREATE,
	UMB_DICTIONARY_ITEM_PERMISSION_DELETE,
	UMB_DICTIONARY_ITEM_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.DictionaryItem',
		name: 'Dictionary Item Global Permission',
		meta: {
			allow: [
				UMB_DICTIONARY_ITEM_PERMISSION_CREATE,
				UMB_DICTIONARY_ITEM_PERMISSION_UPDATE,
				UMB_DICTIONARY_ITEM_PERMISSION_DELETE,
			],
		},
	},
];
