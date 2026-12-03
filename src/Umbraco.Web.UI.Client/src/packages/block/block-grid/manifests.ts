import { manifests as clipboardManifests } from './clipboard/manifests.js';
import { manifests as componentManifests } from './components/manifests.js';
import { manifests as propertyActionManifests } from './property-actions/manifests.js';
import { manifests as propertyEditorManifests } from './property-editors/manifests.js';
import { manifests as propertyValueClonerManifests } from './property-value-cloner/manifests.js';
import { manifests as propertyValueDiffManifests } from './property-value-diff/manifests.js';
import { manifests as validationManifests } from './validation/manifests.js';
import { manifests as workspaceManifests } from './workspace/manifests.js';
import { manifests as valueSummaryManifests } from './property-editors/block-grid-editor/value-summary/manifests.js';
import type { UmbExtensionManifestKind } from '@umbraco-cms/backoffice/extension-registry';

export const manifests: Array<UmbExtensionManifest | UmbExtensionManifestKind> = [
	...clipboardManifests,
	...componentManifests,
	...propertyActionManifests,
	...propertyEditorManifests,
	...propertyValueClonerManifests,
	...propertyValueDiffManifests,
	...validationManifests,
	...workspaceManifests,
	...valueSummaryManifests,
];
