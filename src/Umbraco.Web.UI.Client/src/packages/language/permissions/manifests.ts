import {
	UMB_LANGUAGE_PERMISSION_CREATE,
	UMB_LANGUAGE_PERMISSION_DELETE,
	UMB_LANGUAGE_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.Language',
		name: 'Language Global Permission',
		meta: { allow: [UMB_LANGUAGE_PERMISSION_CREATE, UMB_LANGUAGE_PERMISSION_UPDATE, UMB_LANGUAGE_PERMISSION_DELETE] },
	},
];
