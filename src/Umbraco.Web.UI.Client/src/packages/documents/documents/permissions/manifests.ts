import { UMB_DOCUMENT_PERMISSION_TYPE, UMB_DOCUMENT_PERMISSIONS } from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'permissionTypeEvaluator',
		alias: 'Umb.PermissionTypeEvaluator.Document',
		name: 'Document Permission Type Evaluator',
		forPermissionType: UMB_DOCUMENT_PERMISSION_TYPE,
		forPermissionVerbs: UMB_DOCUMENT_PERMISSIONS,
		api: () => import('./evaluator/document-permission-type-evaluator.js'),
	},
	{
		type: 'globalContext',
		alias: 'Umb.GlobalContext.CurrentUserDocumentPermissionSource',
		name: 'Current User Document Permission Source',
		api: () => import('./source/current-user-document-permission-source.controller.js'),
	},
];
