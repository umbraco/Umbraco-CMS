import type {
	UmbPropertyValueDiffApi,
	UmbPropertyValueDiffArgs,
	UmbPropertyValueDiffContextArgs,
	UmbPropertyValueDiffModel,
} from './types.js';
import { umbPropertyValueToText } from './property-value-to-text.function.js';
import { umbTextDiff } from './text-diff.function.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { createExtensionApi } from '@umbraco-cms/backoffice/extension-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';

/**
 * Compares two values of a property with the `propertyValueDiff` registered for its editor, or as text when the
 * editor has none or its comparison fails.
 */
export class UmbPropertyValueDiffController extends UmbControllerBase {
	#apis = new Map<string, Promise<UmbPropertyValueDiffApi | undefined>>();

	/**
	 * Compares two values of a property.
	 * @param {UmbPropertyValueDiffArgs} args - The values and the editor they belong to.
	 * @returns {Promise<UmbPropertyValueDiffModel>} The comparison.
	 */
	async diff(args: UmbPropertyValueDiffArgs): Promise<UmbPropertyValueDiffModel> {
		try {
			const api = await this.#getApi(args.editorAlias);
			if (api) return await api.diff(args);
		} catch (error) {
			// A value the comparison does not understand, or whose comparison does not load, is still shown, as text.
			console.warn(`The comparison of ${args.editorAlias} values failed, so they are compared as text.`, error);
		}
		return umbTextDiff(umbPropertyValueToText(args.before), umbPropertyValueToText(args.after));
	}

	/**
	 * Reads a value of a property as plain text.
	 * @param {unknown} value - The value.
	 * @param {UmbPropertyValueDiffContextArgs} args - The editor the value belongs to.
	 * @returns {Promise<string>} The text.
	 */
	async toText(value: unknown, args: UmbPropertyValueDiffContextArgs): Promise<string> {
		try {
			const api = await this.#getApi(args.editorAlias);
			if (api?.toText) return await api.toText(value, args);
		} catch (error) {
			console.warn(`Reading a ${args.editorAlias} value as text failed.`, error);
		}
		return umbPropertyValueToText(value);
	}

	#getApi(editorAlias: string): Promise<UmbPropertyValueDiffApi | undefined> {
		let api = this.#apis.get(editorAlias);
		if (!api) {
			const manifest = umbExtensionsRegistry.getByTypeAndFilter(
				'propertyValueDiff',
				(x) => x.forEditorAlias === editorAlias,
			)[0];
			// A miss is not kept, as the extension may register later.
			if (!manifest) return Promise.resolve(undefined);
			api = createExtensionApi(this, manifest);
			this.#apis.set(editorAlias, api);
		}
		return api;
	}

	override destroy(): void {
		this.#apis.forEach((api) => api.then((x) => x?.destroy()));
		this.#apis.clear();
		super.destroy();
	}
}
