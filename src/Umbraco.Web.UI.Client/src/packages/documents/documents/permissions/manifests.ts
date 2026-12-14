import { UMB_DOCUMENT_ENTITY_TYPE, UMB_DOCUMENT_ROOT_ENTITY_TYPE } from '../entity.js';
import { UMB_DOCUMENT_RECYCLE_BIN_ROOT_ENTITY_TYPE } from '../recycle-bin/root/entity.js';
import { UMB_DOCUMENT_PERMISSION_TYPE } from './constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'permissionTypeEvaluator',
		alias: 'Umb.PermissionTypeEvaluator.Document',
		name: 'Document Permission Type Evaluator',
		forPermissionType: UMB_DOCUMENT_PERMISSION_TYPE,
		forEntityTypes: [
			UMB_DOCUMENT_ENTITY_TYPE,
			UMB_DOCUMENT_ROOT_ENTITY_TYPE,
			UMB_DOCUMENT_RECYCLE_BIN_ROOT_ENTITY_TYPE,
		],
		api: () => import('./evaluator/document-permission-type-evaluator.js'),
	},
];
