import { manifests as collectionManifests } from './collection/manifests.js';
import { manifests as configurationManifests } from './configuration/manifests.js';
import { manifests as dataTypeRootManifest } from './data-type-root/manifests.js';
import { manifests as entityActions } from './entity-actions/manifests.js';
import { manifests as menuManifests } from './menu/manifests.js';
import { manifests as modalManifests } from './modals/manifests.js';
import { manifests as referenceManifests } from './reference/manifests.js';
import { manifests as repositoryManifests } from './repository/manifests.js';
import { manifests as searchProviderManifests } from './search/manifests.js';
import { manifests as treeManifests } from './tree/manifests.js';
import { manifests as workspaceManifests } from './workspace/manifests.js';
import { manifests as permissionManifests } from './permissions/manifests.js';
import * as entryPointModule from './entry-point.js';
import type { UmbExtensionManifestKind } from '@umbraco-cms/backoffice/extension-registry';

export const manifests: Array<UmbExtensionManifest | UmbExtensionManifestKind> = [
	...permissionManifests,
	...collectionManifests,
	...configurationManifests,
	...dataTypeRootManifest,
	...entityActions,
	...menuManifests,
	...modalManifests,
	...referenceManifests,
	...repositoryManifests,
	...searchProviderManifests,
	...treeManifests,
	...workspaceManifests,
	{
		name: 'Data Type Backoffice Entry Point',
		alias: 'Umb.EntryPoint.DataType',
		type: 'backofficeEntryPoint',
		js: entryPointModule,
	},
];

export const name = 'Umbraco.Core.DataTypes';
export const extensions = [
	{
		name: 'Data Type Bundle',
		alias: 'Umb.Bundle.DataType',
		type: 'bundle',
		js: {
			manifests,
		},
	},
];
