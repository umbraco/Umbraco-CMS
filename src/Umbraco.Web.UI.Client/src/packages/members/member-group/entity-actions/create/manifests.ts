import { UMB_MEMBER_GROUP_ROOT_ENTITY_TYPE } from '../../entity.js';
import { UMB_MEMBER_GROUP_PERMISSION_CREATE } from '../../permissions/constants.js';
import { manifests as defaultManifests } from './default/manifests.js';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityAction',
		kind: 'create',
		alias: 'Umb.EntityAction.MemberGroup.Create',
		name: 'Create Member Group Entity Action',
		weight: 1200,
		forEntityTypes: [UMB_MEMBER_GROUP_ROOT_ENTITY_TYPE],
		conditions: [{ alias: UMB_PERMISSION_CONDITION_ALIAS, allOf: [UMB_MEMBER_GROUP_PERMISSION_CREATE] }],
	},
	...defaultManifests,
];
