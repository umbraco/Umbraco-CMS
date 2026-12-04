import type { UmbPropertyValueDiffApi } from './types.js';
import type { ManifestApi } from '@umbraco-cms/backoffice/extension-api';

/**
 * Compares two values of a property editor and describes the difference in terms an editor recognises, for
 * example the components of a structured value rather than the characters of its serialised form.
 * Values of editors without one are compared as text.
 */
export interface ManifestPropertyValueDiff extends ManifestApi<UmbPropertyValueDiffApi> {
	type: 'propertyValueDiff';
	forEditorAlias: string;
}

declare global {
	interface UmbExtensionManifestMap {
		ManifestPropertyValueDiff: ManifestPropertyValueDiff;
	}
}
