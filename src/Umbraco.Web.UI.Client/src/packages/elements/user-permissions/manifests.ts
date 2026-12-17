import { UMB_ELEMENT_ENTITY_TYPE } from '../entity.js';
import { manifests as conditions } from './conditions/manifests.js';
import { manifests as repositoryManifests } from './repository/manifests.js';
import {
	UMB_ELEMENT_PERMISSION_CREATE,
	UMB_ELEMENT_PERMISSION_DELETE,
	UMB_ELEMENT_PERMISSION_DUPLICATE,
	UMB_ELEMENT_PERMISSION_MOVE,
	UMB_ELEMENT_PERMISSION_PUBLISH,
	UMB_ELEMENT_PERMISSION_READ,
	UMB_ELEMENT_PERMISSION_ROLLBACK,
	UMB_ELEMENT_PERMISSION_UNPUBLISH,
	UMB_ELEMENT_PERMISSION_UPDATE,
} from '../permissions/constants.js';
import type {
	ManifestEntityUserPermission,
	ManifestGranularUserPermission,
} from '@umbraco-cms/backoffice/user-permission';

const entityUserPermissions: Array<ManifestEntityUserPermission> = [
	{
		type: 'entityUserPermission',
		alias: 'Umb.EntityUserPermission.Element.Create',
		name: 'Create Element User Permission',
		weight: 90,
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		meta: {
			verbs: [UMB_ELEMENT_PERMISSION_CREATE],
			label: '#userPermissions_create',
			description: '#userPermissions_create_element',
		},
	},
	{
		type: 'entityUserPermission',
		alias: 'Umb.EntityUserPermission.Element.Delete',
		name: 'Delete Element User Permission',
		weight: 80,
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		meta: {
			verbs: [UMB_ELEMENT_PERMISSION_DELETE],
			label: '#userPermissions_delete',
			description: '#userPermissions_delete_element',
		},
	},
	{
		type: 'entityUserPermission',
		alias: 'Umb.EntityUserPermission.Element.Duplicate',
		name: 'Duplicate Element User Permission',
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		meta: {
			verbs: [UMB_ELEMENT_PERMISSION_DUPLICATE],
			label: '#userPermissions_duplicate',
			description: '#userPermissions_duplicate_element',
			group: 'structure',
		},
	},
	{
		type: 'entityUserPermission',
		alias: 'Umb.EntityUserPermission.Element.Move',
		name: 'Move Element User Permission',
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		meta: {
			verbs: [UMB_ELEMENT_PERMISSION_MOVE],
			label: '#userPermissions_move',
			description: '#userPermissions_move_element',
			group: 'structure',
		},
	},
	{
		type: 'entityUserPermission',
		alias: 'Umb.EntityUserPermission.Element.Publish',
		name: 'Publish Element User Permission',
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		meta: {
			verbs: [UMB_ELEMENT_PERMISSION_PUBLISH],
			label: '#userPermissions_publish',
			description: '#userPermissions_publish_element',
		},
	},
	{
		type: 'entityUserPermission',
		alias: 'Umb.EntityUserPermission.Element.Read',
		name: 'Read Element User Permission',
		weight: 100,
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		meta: {
			verbs: [UMB_ELEMENT_PERMISSION_READ],
			label: '#userPermissions_read',
			description: '#userPermissions_read_element',
		},
	},
	{
		type: 'entityUserPermission',
		alias: 'Umb.EntityUserPermission.Element.Rollback',
		name: 'Rollback Element User Permission',
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		meta: {
			verbs: [UMB_ELEMENT_PERMISSION_ROLLBACK],
			label: '#userPermissions_rollback',
			description: '#userPermissions_rollback_element',
			group: 'administration',
		},
	},
	{
		type: 'entityUserPermission',
		alias: 'Umb.EntityUserPermission.Element.Unpublish',
		name: 'Unpublish Element User Permission',
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		meta: {
			verbs: [UMB_ELEMENT_PERMISSION_UNPUBLISH],
			label: '#userPermissions_unpublish',
			description: '#userPermissions_unpublish_element',
		},
	},
	{
		type: 'entityUserPermission',
		alias: 'Umb.EntityUserPermission.Element.Update',
		name: 'Update Element User Permission',
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		meta: {
			verbs: [UMB_ELEMENT_PERMISSION_UPDATE],
			label: '#userPermissions_update',
			description: '#userPermissions_update_element',
		},
	},
];

const granularPermissions: Array<ManifestGranularUserPermission> = [
	{
		type: 'userGranularPermission',
		alias: 'Umb.UserGranularPermission.Element',
		name: 'Element Granular User Permission',
		weight: 1000,
		forEntityTypes: [UMB_ELEMENT_ENTITY_TYPE],
		element: () => import('./input-element-granular-user-permission.element.js'),
		meta: {
			schemaType: 'ElementPermissionPresentationModel',
			label: '#user_permissionsGranular',
			description: '{#userPermissions_granular_element}',
		},
	},
];

export const manifests: Array<UmbExtensionManifest> = [
	...conditions,
	...entityUserPermissions,
	...granularPermissions,
	...repositoryManifests,
];
