import {
	UMB_BLOCK_ENTRY_HAS_SETTINGS_CONDITION_ALIAS,
	UMB_BLOCK_ENTRY_HAS_EXTERNAL_CONTENT_CONDITION_ALIAS,
	UMB_BLOCK_ENTRY_IS_ALLOWED_IN_LIBRARY_CONDITION_ALIAS,
	UMB_BLOCK_ENTRY_IS_EXPOSED_CONDITION_ALIAS,
	UMB_BLOCK_ENTRY_IS_READ_ONLY_CONDITION_ALIAS,
	UMB_BLOCK_ENTRY_IS_UNSUPPORTED_CONDITION_ALIAS,
	UMB_BLOCK_WORKSPACE_HAS_CONTENT_CONDITION_ALIAS,
	UMB_BLOCK_WORKSPACE_SHOW_CONTENT_EDIT_CONDITION_ALIAS,
	UMB_BLOCK_ENTRY_VARIES_BY_VARIANT_CONDITION_ALIAS,
	UMB_BLOCK_WORKSPACE_VARIES_BY_VARIANT_CONDITION_ALIAS,
} from './constants.js';
import UmbBlockEntryHasSettingsCondition from './block-entry-has-settings.condition.js';
import UmbBlockEntryHasExternalContentCondition from './block-entry-has-external-content.condition.js';
import UmbBlockEntryIsAllowedInLibraryCondition from './block-entry-is-allowed-in-library.condition.js';
import UmbBlockEntryIsExposedCondition from './block-entry-is-exposed.condition.js';
import UmbBlockEntryIsReadOnlyCondition from './block-entry-is-read-only.condition.js';
import UmbBlockEntryIsUnsupportedCondition from './block-entry-is-unsupported.condition.js';
import UmbBlockEntryShowContentEditCondition from './block-entry-show-content-edit.condition.js';
import UmbBlockWorkspaceHasContentCondition from './block-workspace-has-content.condition.js';
import UmbBlockEntryVariesByVariantCondition from './block-entry-varies-by-variant.condition.js';
import UmbBlockWorkspaceHasSettingsCondition from './block-workspace-has-settings.condition.js';
import UmbBlockWorkspaceIsExposedCondition from './block-workspace-is-exposed.condition.js';
import UmbBlockWorkspaceIsReadOnlyCondition from './block-workspace-is-readonly.condition.js';
import UmbBlockWorkspaceShowContentEditCondition from './block-workspace-show-content-edit.condition.js';
import UmbBlockWorkspaceVariesByVariantCondition from './block-workspace-varies-by-variant.condition.js';
import type { ManifestCondition } from '@umbraco-cms/backoffice/extension-api';

export const manifests: Array<ManifestCondition> = [
	{
		type: 'condition',
		name: 'Block Has Settings Condition',
		alias: 'Umb.Condition.BlockWorkspaceHasSettings',
		api: UmbBlockWorkspaceHasSettingsCondition,
	},
	{
		type: 'condition',
		name: 'Block Workspace Has Content Condition',
		alias: UMB_BLOCK_WORKSPACE_HAS_CONTENT_CONDITION_ALIAS,
		api: UmbBlockWorkspaceHasContentCondition,
	},
	{
		type: 'condition',
		name: 'Block Workspace Show Content Edit Condition',
		alias: UMB_BLOCK_WORKSPACE_SHOW_CONTENT_EDIT_CONDITION_ALIAS,
		api: UmbBlockWorkspaceShowContentEditCondition,
	},
	{
		type: 'condition',
		name: 'Block Show Content Edit Condition',
		alias: 'Umb.Condition.BlockEntryShowContentEdit',
		api: UmbBlockEntryShowContentEditCondition,
	},
	{
		type: 'condition',
		name: 'Block Workspace Is Exposed Condition',
		alias: 'Umb.Condition.BlockWorkspaceIsExposed',
		api: UmbBlockWorkspaceIsExposedCondition,
	},
	{
		type: 'condition',
		name: 'Block Workspace Is ReadOnly Condition',
		alias: 'Umb.Condition.BlockWorkspaceIsReadOnly',
		api: UmbBlockWorkspaceIsReadOnlyCondition,
	},
	{
		type: 'condition',
		name: 'Block Entry Has Settings Condition',
		alias: UMB_BLOCK_ENTRY_HAS_SETTINGS_CONDITION_ALIAS,
		api: UmbBlockEntryHasSettingsCondition,
	},
	{
		type: 'condition',
		name: 'Block Entry Is Exposed Condition',
		alias: UMB_BLOCK_ENTRY_IS_EXPOSED_CONDITION_ALIAS,
		api: UmbBlockEntryIsExposedCondition,
	},
	{
		type: 'condition',
		name: 'Block Entry Has External Content Condition',
		alias: UMB_BLOCK_ENTRY_HAS_EXTERNAL_CONTENT_CONDITION_ALIAS,
		api: UmbBlockEntryHasExternalContentCondition,
	},
	{
		type: 'condition',
		name: 'Block Entry Is ReadOnly Condition',
		alias: UMB_BLOCK_ENTRY_IS_READ_ONLY_CONDITION_ALIAS,
		api: UmbBlockEntryIsReadOnlyCondition,
	},
	{
		type: 'condition',
		name: 'Block Entry Is Allowed In Library Condition',
		alias: UMB_BLOCK_ENTRY_IS_ALLOWED_IN_LIBRARY_CONDITION_ALIAS,
		api: UmbBlockEntryIsAllowedInLibraryCondition,
	},
	{
		type: 'condition',
		name: 'Block Entry Is Unsupported Condition',
		alias: UMB_BLOCK_ENTRY_IS_UNSUPPORTED_CONDITION_ALIAS,
		api: UmbBlockEntryIsUnsupportedCondition,
	},
	{
		type: 'condition',
		name: 'Block Entry Varies By Variant Condition',
		alias: UMB_BLOCK_ENTRY_VARIES_BY_VARIANT_CONDITION_ALIAS,
		api: UmbBlockEntryVariesByVariantCondition,
	},
	{
		type: 'condition',
		name: 'Block Workspace Varies By Variant Condition',
		alias: UMB_BLOCK_WORKSPACE_VARIES_BY_VARIANT_CONDITION_ALIAS,
		api: UmbBlockWorkspaceVariesByVariantCondition,
	},
];
