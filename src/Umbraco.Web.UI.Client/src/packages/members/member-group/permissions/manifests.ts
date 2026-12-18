import {
	UMB_MEMBER_GROUP_PERMISSION_CREATE,
	UMB_MEMBER_GROUP_PERMISSION_DELETE,
	UMB_MEMBER_GROUP_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.MemberGroup',
		name: 'Member Group Global Permission',
		meta: {
			allow: [
				UMB_MEMBER_GROUP_PERMISSION_CREATE,
				UMB_MEMBER_GROUP_PERMISSION_UPDATE,
				UMB_MEMBER_GROUP_PERMISSION_DELETE,
			],
		},
	},
];
