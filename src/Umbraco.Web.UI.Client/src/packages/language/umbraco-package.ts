import { manifest as multiLanguageConditionManifest } from './conditions/multiple-app-languages/multiple-app-languages.condition.js';
import { manifest as userPermissionConditionManifest } from './conditions/language-user-permission/manifests.js';
import { manifests as appLanguageSelect } from './app-language-select/manifests.js';
import { manifests as collectionManifests } from './collection/manifests.js';
import { manifests as entityActions } from './entity-actions/manifests.js';
import { manifests as globalContextManifests } from './global-contexts/manifests.js';
import { manifests as itemManifests } from './item/manifests.js';
import { manifests as menuManifests } from './menu/manifests.js';
import { manifests as modalManifests } from './modals/manifests.js';
import { manifests as propertyEditorManifests } from './property-editor/manifests.js';
import { manifests as repositoryManifests } from './repository/manifests.js';
import { manifests as workspaceManifests } from './workspace/manifests.js';
import { manifests as permissionManifests } from './permissions/manifests.js';
import * as entryPointModule from './entry-point.js';
import { UMB_WORKSPACE_CONDITION_ALIAS } from '@umbraco-cms/backoffice/workspace';

export const manifests: Array<UmbExtensionManifest> = [
	...permissionManifests,
	...appLanguageSelect,
	...collectionManifests,
	...entityActions,
	...globalContextManifests,
	...itemManifests,
	...menuManifests,
	...modalManifests,
	...propertyEditorManifests,
	...repositoryManifests,
	...workspaceManifests,
	multiLanguageConditionManifest,
	userPermissionConditionManifest,
	{
		type: 'workspaceContext',
		name: 'Document Language Access Workspace Context',
		alias: 'Umb.WorkspaceContext.DocumentLanguageAccess',
		api: () => import('./permissions/language-access.workspace.context.js'),
		conditions: [
			{
				alias: UMB_WORKSPACE_CONDITION_ALIAS,
				match: 'Umb.Workspace.Document',
			},
		],
	},
	{
		name: 'Language Backoffice Entry Point',
		alias: 'Umb.EntryPoint.Language',
		type: 'backofficeEntryPoint',
		js: entryPointModule,
	},
];

export const name = 'Umbraco.Core.Language';
export const extensions = [
	{
		name: 'Language Bundle',
		alias: 'Umb.Bundle.Language',
		type: 'bundle',
		js: {
			manifests,
		},
	},
];
