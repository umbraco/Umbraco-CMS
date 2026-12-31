import { UMB_DOCUMENT_ENTITY_TYPE } from '../../entity.js';
import {
	UMB_DOCUMENT_PERMISSION_READ,
	UMB_DOCUMENT_PERMISSION_CREATE_BLUEPRINT,
	UMB_DOCUMENT_PERMISSION_DELETE,
	UMB_DOCUMENT_PERMISSION_CREATE,
	UMB_DOCUMENT_PERMISSION_NOTIFICATIONS,
	UMB_DOCUMENT_PERMISSION_PUBLISH,
	UMB_DOCUMENT_PERMISSION_UNPUBLISH,
	UMB_DOCUMENT_PERMISSION_UPDATE,
	UMB_DOCUMENT_PERMISSION_DUPLICATE,
	UMB_DOCUMENT_PERMISSION_MOVE,
	UMB_DOCUMENT_PERMISSION_SORT,
	UMB_DOCUMENT_PERMISSION_CULTURE_AND_HOSTNAMES,
	UMB_DOCUMENT_PERMISSION_PUBLIC_ACCESS,
	UMB_DOCUMENT_PERMISSION_ROLLBACK,
} from '../../permissions/constants.js';
import { manifests as repositoryManifests } from './repository/manifests.js';
import { manifests as conditionManifests } from './conditions/manifests.js';
import type {
	ManifestGranularUserPermission,
	ManifestEntityUserPermission,
} from '@umbraco-cms/backoffice/user-permission';
import type { UmbExtensionManifestKind } from '@umbraco-cms/backoffice/extension-registry';

const permissions: Array<ManifestEntityUserPermission> = [
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_READ,
		weight: 1400,
		name: 'Read Document User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.Read'],
			label: '#actions_read',
			description: '#actionDescriptions_read',
		},
	},
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_CREATE_BLUEPRINT,
		weight: 1300,
		name: 'Create Document Blueprint User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.CreateBlueprint'],
			label: '#actions_createblueprint',
			description: '#actionDescriptions_createblueprint',
		},
	},
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_DELETE,
		weight: 1200,
		name: 'Delete Document User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.Delete'],
			label: '#actions_delete',
			description: '#actionDescriptions_delete',
		},
	},
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_CREATE,
		weight: 1100,
		name: 'Create Document User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.Create'],
			label: '#actions_createFor',
			description: '#actionDescriptions_create',
		},
	},
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_NOTIFICATIONS,
		weight: 1000,
		name: 'Document Notifications User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.Notifications'],
			label: '#actions_notify',
			description: '#actionDescriptions_notify',
		},
	},
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_PUBLISH,
		weight: 900,
		name: 'Publish Document User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.Publish'],
			label: '#actions_publish',
			description: '#actionDescriptions_publish',
		},
	},
	/*{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_PERMISSIONS,
		name: 'Document Permissions User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.Permissions'],
			label: '#actions_setPermissions',
			description: '#actionDescriptions_rights',
		},
	},*/
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_UNPUBLISH,
		weight: 800,
		name: 'Unpublish Document User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.Unpublish'],
			label: '#actions_unpublish',
			description: '#actionDescriptions_unpublish',
		},
	},
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_UPDATE,
		weight: 700,
		name: 'Update Document User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.Update'],
			label: '#actions_update',
			description: '#actionDescriptions_update',
		},
	},
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_DUPLICATE,
		weight: 600,
		name: 'Duplicate Document User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.Duplicate'],
			label: '#actions_copy',
			description: '#actionDescriptions_copy',
			group: 'structure',
		},
	},
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_MOVE,
		weight: 500,
		name: 'Move Document User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.Move'],
			label: '#actions_move',
			description: '#actionDescriptions_move',
			group: 'structure',
		},
	},
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_SORT,
		weight: 400,
		name: 'Sort Document User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.Sort'],
			label: '#actions_sort',
			description: '#actionDescriptions_sort',
			group: 'structure',
		},
	},
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_CULTURE_AND_HOSTNAMES,
		weight: 300,
		name: 'Document Culture And Hostnames User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.CultureAndHostnames'],
			label: '#actions_assigndomain',
			description: '#actionDescriptions_assignDomain',
			group: 'administration',
		},
	},
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_PUBLIC_ACCESS,
		weight: 200,
		name: 'Document Public Access User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.PublicAccess'],
			label: '#actions_protect',
			description: '#actionDescriptions_protect',
			group: 'administration',
		},
	},
	{
		type: 'entityUserPermission',
		alias: UMB_DOCUMENT_PERMISSION_ROLLBACK,
		weight: 100,
		name: 'Document Rollback User Permission',
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		meta: {
			verbs: ['Umb.Document.Rollback'],
			label: '#actions_rollback',
			description: '#actionDescriptions_rollback',
			group: 'administration',
		},
	},
];

export const granularPermissions: Array<ManifestGranularUserPermission> = [
	{
		type: 'userGranularPermission',
		alias: 'Umb.UserGranularPermission.Document',
		name: 'Document Granular User Permission',
		weight: 1000,
		forEntityTypes: [UMB_DOCUMENT_ENTITY_TYPE],
		element: () =>
			import('./input-document-granular-user-permission/input-document-granular-user-permission.element.js'),
		meta: {
			schemaType: 'DocumentPermissionPresentationModel',
			label: '#user_permissionsGranular',
			description: '{#user_granularRightsDescription}',
		},
	},
];

export const manifests: Array<UmbExtensionManifest | UmbExtensionManifestKind> = [
	...repositoryManifests,
	...permissions,
	...granularPermissions,
	...conditionManifests,
];
