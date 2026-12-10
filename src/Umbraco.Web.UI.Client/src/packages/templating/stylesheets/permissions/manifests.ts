import {
	UMB_STYLESHEET_PERMISSION_CREATE,
	UMB_STYLESHEET_PERMISSION_DELETE,
	UMB_STYLESHEET_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.Stylesheet',
		name: 'Stylesheet Global Permission',
		meta: {
			allow: [UMB_STYLESHEET_PERMISSION_CREATE, UMB_STYLESHEET_PERMISSION_UPDATE, UMB_STYLESHEET_PERMISSION_DELETE],
		},
	},
];
