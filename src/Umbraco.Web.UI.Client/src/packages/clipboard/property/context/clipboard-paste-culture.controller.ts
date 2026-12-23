import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { createExtensionApi } from '@umbraco-cms/backoffice/extension-api';
import { UmbExtensionsManifestCache } from '@umbraco-cms/backoffice/extension-registry';
import type {
	ManifestPropertyValueResolver,
	UmbPropertyValueDataPotentiallyWithEditorAlias,
} from '@umbraco-cms/backoffice/property';

type UmbInnerPropertyValue = UmbPropertyValueDataPotentiallyWithEditorAlias & { culture?: string | null };

/**
 * Moves the culture-variant values held inside a pasted property value to the culture they are pasted into.
 * @internal
 */
export class UmbClipboardPasteCultureController extends UmbControllerBase {
	#resolvers = new UmbExtensionsManifestCache<ManifestPropertyValueResolver>(
		this,
		'propertyValueResolver',
		(manifest, editorAlias) => manifest.forEditorAlias === editorAlias,
	);

	/**
	 * Moves the inner values of a property, at any depth, to the given culture.
	 * @param {UmbPropertyValueDataPotentiallyWithEditorAlias} property - The property data being pasted.
	 * @param {string} culture - The culture of the property that receives the value.
	 * @returns {Promise<UmbPropertyValueDataPotentiallyWithEditorAlias>} - The property data with its inner values in the given culture.
	 */
	async process<ValueType = unknown>(
		property: UmbPropertyValueDataPotentiallyWithEditorAlias<ValueType>,
		culture: string,
	): Promise<UmbPropertyValueDataPotentiallyWithEditorAlias<ValueType>> {
		const result = await this.#processProperty(property, culture);
		this.destroy();
		return result;
	}

	async #processProperty<PropertyType extends UmbPropertyValueDataPotentiallyWithEditorAlias>(
		property: PropertyType,
		culture: string,
	): Promise<PropertyType> {
		if (!property.editorAlias) return property;

		const manifest = this.#resolvers.getManifests(property.editorAlias)[0];
		if (!manifest) return property;

		const api = await createExtensionApi(this, manifest);
		if (!api?.processValues) return property;

		// TODO: Setting the manifest on the api is legacy, the implementation should not have to do this. [NL]
		api.manifest = manifest;

		const processed = await api.processValues(property, (values) => this.#processInnerValues(values, culture));
		return (processed as PropertyType | undefined) ?? property;
	}

	async #processInnerValues(
		values: Array<UmbInnerPropertyValue>,
		culture: string,
	): Promise<Array<UmbInnerPropertyValue>> {
		const cultures = new Set(values.map((value) => value.culture).filter(Boolean));

		// Values for several cultures cannot be moved to a single one without discarding some of them.
		if (cultures.size > 1) return values;

		return Promise.all(
			values.map((value) => this.#processProperty(value.culture ? { ...value, culture } : value, culture)),
		);
	}
}
