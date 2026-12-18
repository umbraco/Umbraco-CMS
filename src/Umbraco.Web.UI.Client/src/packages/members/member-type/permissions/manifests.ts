import {
	UMB_MEMBER_TYPE_PERMISSION_CREATE,
	UMB_MEMBER_TYPE_PERMISSION_DELETE,
	UMB_MEMBER_TYPE_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.MemberType',
		name: 'Member Type Global Permission',
		meta: {
			allow: [UMB_MEMBER_TYPE_PERMISSION_CREATE, UMB_MEMBER_TYPE_PERMISSION_UPDATE, UMB_MEMBER_TYPE_PERMISSION_DELETE],
		},
	},
];
