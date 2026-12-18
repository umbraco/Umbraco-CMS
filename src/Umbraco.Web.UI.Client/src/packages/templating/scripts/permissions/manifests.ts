import {
	UMB_SCRIPT_PERMISSION_CREATE,
	UMB_SCRIPT_PERMISSION_DELETE,
	UMB_SCRIPT_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.Script',
		name: 'Script Global Permission',
		meta: { allow: [UMB_SCRIPT_PERMISSION_CREATE, UMB_SCRIPT_PERMISSION_UPDATE, UMB_SCRIPT_PERMISSION_DELETE] },
	},
];
