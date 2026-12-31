import {
	UMB_DOCUMENT_TYPE_PERMISSION_CREATE,
	UMB_DOCUMENT_TYPE_PERMISSION_DELETE,
	UMB_DOCUMENT_TYPE_PERMISSION_UPDATE,
} from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'globalPermission',
		alias: 'Umb.GlobalPermission.DocumentType',
		name: 'Document Type Global Permission',
		meta: {
			allow: [
				UMB_DOCUMENT_TYPE_PERMISSION_CREATE,
				UMB_DOCUMENT_TYPE_PERMISSION_UPDATE,
				UMB_DOCUMENT_TYPE_PERMISSION_DELETE,
			],
		},
	},
];
