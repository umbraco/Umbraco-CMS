import {
	UMB_MEDIA_TYPE_PERMISSION_CREATE,
	UMB_MEDIA_TYPE_PERMISSION_DELETE,
	UMB_MEDIA_TYPE_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.MediaType',
		name: 'Media Type Global Permission',
		meta: {
			allow: [UMB_MEDIA_TYPE_PERMISSION_CREATE, UMB_MEDIA_TYPE_PERMISSION_UPDATE, UMB_MEDIA_TYPE_PERMISSION_DELETE],
		},
	},
];
