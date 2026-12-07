import {
	UMB_WEBHOOK_PERMISSION_CREATE,
	UMB_WEBHOOK_PERMISSION_DELETE,
	UMB_WEBHOOK_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.Webhook',
		name: 'Webhook Global Permission',
		meta: { allow: [UMB_WEBHOOK_PERMISSION_CREATE, UMB_WEBHOOK_PERMISSION_UPDATE, UMB_WEBHOOK_PERMISSION_DELETE] },
	},
];
