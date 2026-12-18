import { UMB_ELEMENT_RECYCLE_BIN_COLLECTION_ALIAS } from '../../collection/constants.js';
import { UMB_ELEMENT_RECYCLE_BIN_ROOT_ENTITY_TYPE } from '../entity.js';
import { UMB_ELEMENT_RECYCLE_BIN_ROOT_WORKSPACE_ALIAS } from './constants.js';
import { UMB_ELEMENT_FOLDER_PERMISSION_READ, UMB_ELEMENT_PERMISSION_READ } from '../../../permissions/constants.js';
import { UMB_WORKSPACE_CONDITION_ALIAS } from '@umbraco-cms/backoffice/workspace';
import type { ManifestWorkspaceDefaultKind } from '@umbraco-cms/backoffice/workspace';
import type { ManifestWorkspaceViewCollectionKind } from '@umbraco-cms/backoffice/collection';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

const workspace: ManifestWorkspaceDefaultKind = {
	type: 'workspace',
	kind: 'default',
	alias: UMB_ELEMENT_RECYCLE_BIN_ROOT_WORKSPACE_ALIAS,
	name: 'Element Recycle Bin Root Workspace',
	meta: {
		entityType: UMB_ELEMENT_RECYCLE_BIN_ROOT_ENTITY_TYPE,
		headline: '#general_recycleBin',
	},
};

const workspaceView: ManifestWorkspaceViewCollectionKind = {
	type: 'workspaceView',
	kind: 'collection',
	alias: 'Umb.WorkspaceView.ElementRecycleBinRoot.Root',
	name: 'Element Recycle Bin Root Collection Workspace View',
	meta: {
		label: 'Collection',
		pathname: 'collection',
		icon: 'icon-layers',
		collectionAlias: UMB_ELEMENT_RECYCLE_BIN_COLLECTION_ALIAS,
	},
	conditions: [
		{
			alias: UMB_WORKSPACE_CONDITION_ALIAS,
			match: UMB_ELEMENT_RECYCLE_BIN_ROOT_WORKSPACE_ALIAS,
		},
		{
			alias: UMB_PERMISSION_CONDITION_ALIAS,
			oneOf: [UMB_ELEMENT_PERMISSION_READ, UMB_ELEMENT_FOLDER_PERMISSION_READ],
		},
	],
};

export const manifests: Array<UmbExtensionManifest> = [workspace, workspaceView];
