import { UMB_ELEMENT_FOLDER_PERMISSION_TYPE, UMB_ELEMENT_PERMISSION_TYPE } from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'permissionTypeEvaluator',
		alias: 'Umb.PermissionTypeEvaluator.Element',
		name: 'Element Permission Type Evaluator',
		forPermissionType: UMB_ELEMENT_PERMISSION_TYPE,
		api: () => import('./evaluator/element-permission-type-evaluator.js'),
	},
	{
		type: 'permissionTypeEvaluator',
		alias: 'Umb.PermissionTypeEvaluator.ElementFolder',
		name: 'Element Folder Permission Type Evaluator',
		forPermissionType: UMB_ELEMENT_FOLDER_PERMISSION_TYPE,
		api: () => import('./evaluator/element-folder-permission-type-evaluator.js'),
	},
];
