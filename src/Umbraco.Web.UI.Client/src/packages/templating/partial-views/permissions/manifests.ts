import {
	UMB_PARTIAL_VIEW_PERMISSION_CREATE,
	UMB_PARTIAL_VIEW_PERMISSION_DELETE,
	UMB_PARTIAL_VIEW_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.PartialView',
		name: 'Partial View Global Permission',
		meta: {
			allow: [
				UMB_PARTIAL_VIEW_PERMISSION_CREATE,
				UMB_PARTIAL_VIEW_PERMISSION_UPDATE,
				UMB_PARTIAL_VIEW_PERMISSION_DELETE,
			],
		},
	},
];
