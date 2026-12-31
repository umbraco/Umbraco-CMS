import {
	UMB_TEMPLATE_PERMISSION_CREATE,
	UMB_TEMPLATE_PERMISSION_DELETE,
	UMB_TEMPLATE_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.Template',
		name: 'Template Global Permission',
		meta: { allow: [UMB_TEMPLATE_PERMISSION_CREATE, UMB_TEMPLATE_PERMISSION_UPDATE, UMB_TEMPLATE_PERMISSION_DELETE] },
	},
];
