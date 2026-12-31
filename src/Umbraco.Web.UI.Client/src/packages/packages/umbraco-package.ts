import { manifests as auditLogManifests } from './audit-log/manifests.js';
import { manifests as repositoryManifests } from './package/repository/manifests.js';
import { manifests as packageBuilderManifests } from './package-builder/manifests.js';
import { manifests as packageRepoManifests } from './package-repo/manifests.js';
import { manifests as packageSectionManifests } from './package-section/manifests.js';

export const manifests: Array<UmbExtensionManifest> = [
	...auditLogManifests,
	...repositoryManifests,
	...packageBuilderManifests,
	...packageRepoManifests,
	...packageSectionManifests,
];

export const name = 'Umbraco.Core.PackageManagement';
export const extensions = [
	{
		name: 'Package Management Bundle',
		alias: 'Umb.Bundle.PackageManagement',
		type: 'bundle',
		js: {
			manifests,
		},
	},
];
