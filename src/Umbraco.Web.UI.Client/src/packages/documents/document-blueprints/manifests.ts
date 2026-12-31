import { manifests as auditLogManifests } from './audit-log/manifests.js';
import { manifests as entityActionManifests } from './entity-actions/manifests.js';
import { manifests as itemManifests } from './item/manifests.js';
import { manifests as menuManifests } from './menu/manifests.js';
import { manifests as referenceManifests } from './reference/manifests.js';
import { manifests as repositoryManifests } from './repository/manifests.js';
import { manifests as treeManifests } from './tree/manifests.js';
import { manifests as workspaceManifests } from './workspace/manifests.js';
import * as entryPointModule from './entry-point.js';
import type { UmbExtensionManifestKind } from '@umbraco-cms/backoffice/extension-registry';

export const manifests: Array<UmbExtensionManifest | UmbExtensionManifestKind> = [
	...auditLogManifests,
	...entityActionManifests,
	...itemManifests,
	...menuManifests,
	...referenceManifests,
	...repositoryManifests,
	...treeManifests,
	...workspaceManifests,
	{
		name: 'Document Blueprint Backoffice Entry Point',
		alias: 'Umb.BackofficeEntryPoint.DocumentBlueprint',
		type: 'backofficeEntryPoint',
		js: entryPointModule,
	},
];
