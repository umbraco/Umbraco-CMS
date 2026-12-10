import {
	UMB_DATA_TYPE_PERMISSION_CREATE,
	UMB_DATA_TYPE_PERMISSION_DELETE,
	UMB_DATA_TYPE_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.DataType',
		name: 'Data Type Global Permission',
		meta: {
			allow: [UMB_DATA_TYPE_PERMISSION_CREATE, UMB_DATA_TYPE_PERMISSION_UPDATE, UMB_DATA_TYPE_PERMISSION_DELETE],
		},
	},
];
