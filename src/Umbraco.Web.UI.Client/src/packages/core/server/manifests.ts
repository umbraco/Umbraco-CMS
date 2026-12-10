import { manifests as conditionManifests } from './conditions/manifests.js';
import * as entryPointModule from './entry-point.js';

export const manifests: Array<UmbExtensionManifest> = [
	...conditionManifests,
	{
		name: 'Server Backoffice Entry Point',
		alias: 'Umb.EntryPoint.Server',
		type: 'backofficeEntryPoint',
		js: entryPointModule,
	},
];
