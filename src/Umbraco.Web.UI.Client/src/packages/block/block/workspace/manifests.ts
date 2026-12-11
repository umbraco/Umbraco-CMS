import { UMB_BLOCK_WORKSPACE_HAS_CONTENT_CONDITION_ALIAS, UMB_BLOCK_WORKSPACE_SHOW_CONTENT_EDIT_CONDITION_ALIAS } from '../conditions/constants.js';
import { UMB_BLOCK_WORKSPACE_CONTEXT } from './context/block-workspace.context-token.js';
import {
	UMB_BLOCK_WORKSPACE_ALIAS,
	UMB_BLOCK_WORKSPACE_VIEW_CONTENT,
	UMB_BLOCK_WORKSPACE_VIEW_SETTINGS,
} from './constants.js';
import { manifests as unexposeMenuItemManifests } from './workspace-action-menu-item/unexpose/manifests.js';
import { UMB_WORKSPACE_CONDITION_ALIAS, UmbSubmitWorkspaceAction } from '@umbraco-cms/backoffice/workspace';

export const manifests: Array<UmbExtensionManifest> = [
	...unexposeMenuItemManifests,
	{
		type: 'workspaceAction',
		kind: 'default',
		alias: 'Umb.WorkspaceAction.Block.SubmitCreate',
		name: 'Submit Create Block Workspace Action',
		api: UmbSubmitWorkspaceAction,
		meta: {
			label: '#general_create',
			look: 'primary',
			color: 'positive',
			workspaceContextToken: UMB_BLOCK_WORKSPACE_CONTEXT,
		},
		conditions: [
			{
				alias: UMB_WORKSPACE_CONDITION_ALIAS,
				match: UMB_BLOCK_WORKSPACE_ALIAS,
			},
			{
				alias: 'Umb.Condition.BlockWorkspaceIsExposed',
				match: false,
			},
		],
	},
	{
		type: 'workspaceAction',
		kind: 'default',
		alias: 'Umb.WorkspaceAction.Block.SubmitUpdate',
		name: 'Submit Update Block Workspace Action',
		api: UmbSubmitWorkspaceAction,
		meta: {
			label: '#general_update',
			look: 'primary',
			color: 'positive',
			workspaceContextToken: UMB_BLOCK_WORKSPACE_CONTEXT,
		},
		conditions: [
			{
				alias: UMB_WORKSPACE_CONDITION_ALIAS,
				match: UMB_BLOCK_WORKSPACE_ALIAS,
			},
			{
				alias: 'Umb.Condition.BlockWorkspaceIsExposed',
			},
		],
	},
	{
		type: 'workspace',
		kind: 'routable',
		name: 'Block Workspace',
		alias: UMB_BLOCK_WORKSPACE_ALIAS,
		api: () => import('./context/block-workspace.context.js'),
		meta: {
			entityType: 'block',
		},
	},
	{
		type: 'workspaceView',
		alias: UMB_BLOCK_WORKSPACE_VIEW_CONTENT,
		name: 'Block Workspace Content View',
		element: () => import('./views/edit/block-workspace-view-edit.element.js'),
		weight: 1000,
		meta: {
			label: '#general_content',
			pathname: 'content',
			icon: 'icon-document',
			blockElementManagerName: 'content',
		},
		conditions: [
			{
				alias: UMB_WORKSPACE_CONDITION_ALIAS,
				match: UMB_BLOCK_WORKSPACE_ALIAS,
			},
			{
				alias: UMB_BLOCK_WORKSPACE_HAS_CONTENT_CONDITION_ALIAS,
			},
			{
				alias: UMB_BLOCK_WORKSPACE_SHOW_CONTENT_EDIT_CONDITION_ALIAS,
			},
		],
	} as any,
	// TODO: Fix manifest types so it support additional properties.
	{
		type: 'workspaceView',
		alias: UMB_BLOCK_WORKSPACE_VIEW_SETTINGS,
		name: 'Block Workspace Settings View',
		element: () => import('./views/edit/block-workspace-view-edit.element.js'),
		weight: 900,
		meta: {
			label: '#general_settings',
			pathname: 'settings',
			icon: 'icon-settings',
			blockElementManagerName: 'settings',
		},
		conditions: [
			{
				alias: UMB_WORKSPACE_CONDITION_ALIAS,
				match: UMB_BLOCK_WORKSPACE_ALIAS,
			},
			{
				alias: 'Umb.Condition.BlockWorkspaceHasSettings',
			},
		],
	} as any,
];
