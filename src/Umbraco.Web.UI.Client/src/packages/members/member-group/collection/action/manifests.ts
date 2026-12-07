import { UMB_MEMBER_GROUP_PERMISSION_CREATE } from '../../permissions/constants.js';
import { UMB_COLLECTION_ALIAS_CONDITION } from '@umbraco-cms/backoffice/collection';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'collectionAction',
		kind: 'button',
		name: 'Create Member Group Collection Action',
		alias: 'Umb.CollectionAction.MemberGroup.Create',
		weight: 200,
		meta: {
			label: '#general_create',
			href: 'section/member-management/workspace/member-group/create',
		},
		conditions: [
			{ alias: UMB_PERMISSION_CONDITION_ALIAS, allOf: [UMB_MEMBER_GROUP_PERMISSION_CREATE] },
			{
				alias: UMB_COLLECTION_ALIAS_CONDITION,
				match: 'Umb.Collection.MemberGroup',
			},
		],
	},
];
