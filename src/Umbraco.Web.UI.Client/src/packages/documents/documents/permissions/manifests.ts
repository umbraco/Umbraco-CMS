import { UMB_DOCUMENT_PERMISSION_TYPE } from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'permissionTypeEvaluator',
		alias: 'Umb.PermissionTypeEvaluator.Document',
		name: 'Document Permission Type Evaluator',
		forPermissionType: UMB_DOCUMENT_PERMISSION_TYPE,
		api: () => import('./evaluator/document-permission-type-evaluator.js'),
	},
];
