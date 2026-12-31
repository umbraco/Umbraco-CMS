import { manifests as collectionManifests } from './collection/manifests.js';
import { manifests as entityActionManifests } from './entity-actions/manifests.js';
import { manifests as menuManifests } from './menu/manifests.js';
import { manifests as repositoryManifests } from './repository/manifests.js';
import { manifests as workspaceManifests } from './workspace/manifests.js';
import { manifests as permissionManifests } from './permissions/manifests.js';

export const manifests: Array<UmbExtensionManifest> = [
	...permissionManifests,
	...collectionManifests,
	...entityActionManifests,
	...menuManifests,
	...repositoryManifests,
	...workspaceManifests,
];
