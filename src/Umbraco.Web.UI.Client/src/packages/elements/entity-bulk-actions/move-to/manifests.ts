import { UMB_ELEMENT_COLLECTION_ALIAS } from '../../collection/constants.js';
import { UMB_ELEMENT_ENTITY_TYPE } from '../../entity.js';
import { UMB_ELEMENT_TREE_ALIAS } from '../../tree/constants.js';
import { UMB_BULK_MOVE_ELEMENT_REPOSITORY_ALIAS } from './repository/constants.js';
import { manifests as repositoryManifests } from './repository/manifests.js';
import { UMB_ELEMENT_PERMISSION_MOVE } from '../../permissions/constants.js';
import { UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS } from '@umbraco-cms/backoffice/recycle-bin';
import { UMB_COLLECTION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/collection';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityBulkAction',
		kind: 'moveTo',
		alias: 'Umb.EntityBulkAction.Element.MoveTo',
		name: 'Move Element Entity Bulk Action',
		weight: 20,
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		meta: {
			bulkMoveRepositoryAlias: UMB_BULK_MOVE_ELEMENT_REPOSITORY_ALIAS,
			treeAlias: UMB_ELEMENT_TREE_ALIAS,
		},
		conditions: [
			{
				alias: UMB_COLLECTION_CONDITION_ALIAS,
				match: UMB_ELEMENT_COLLECTION_ALIAS,
			},
			{
				alias: UMB_PERMISSION_CONDITION_ALIAS,
				allOf: [UMB_ELEMENT_PERMISSION_MOVE],
			},
			{
				alias: UMB_ENTITY_IS_NOT_TRASHED_CONDITION_ALIAS,
			},
		],
	},
	...repositoryManifests,
];
