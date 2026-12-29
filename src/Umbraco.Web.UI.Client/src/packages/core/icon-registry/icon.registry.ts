import type { UmbIconDefinition, UmbIconModule } from './types.js';
import { loadManifestPlainJs } from '@umbraco-cms/backoffice/extension-api';
import { type UUIIconHost, UUIIconRegistry } from '@umbraco-cms/backoffice/external/uui';

// The SVG lands in the shadow root of whichever element renders it, so it carries its own rule.
const MIRROR_IN_RTL_STYLE = '<style>svg[data-mirror-in-rtl]:dir(rtl){transform:scaleX(-1)}</style>';

const withMirrorInRtl = (svg: string) =>
	svg.replace(/<svg\b([^>]*)>/, `<svg$1 data-mirror-in-rtl>${MIRROR_IN_RTL_STYLE}`);

/**
 * @class UmbIconRegistry
 * @augments {UUIIconRegistry}
 * @description - Icon Registry. Provides icons from the icon manifest. Icons are loaded on demand. All icons are prefixed with 'icon-'
 */
export class UmbIconRegistry extends UUIIconRegistry {
	#initResolve?: () => void;
	#init: Promise<void> = new Promise((resolve) => {
		this.#initResolve = resolve;
	});

	#icons: UmbIconDefinition[] = [];
	#unhandledProviders: Map<string, UUIIconHost> = new Map();

	setIcons(icons: UmbIconDefinition[]) {
		const oldIcons = this.#icons;
		this.#icons = icons;
		if (this.#initResolve) {
			this.#initResolve();
			this.#initResolve = undefined;
		}
		// Go figure out which of the icons are new.
		const newIcons = this.#icons.filter((i) => !oldIcons.find((o) => o.name === i.name));
		newIcons.forEach((icon) => {
			// Do we already have a request for this one, then lets initiate the load for those:
			const unhandled = this.#unhandledProviders.get(icon.name);
			if (unhandled) {
				this.#loadIcon(icon.name, unhandled).then(() => {
					this.#unhandledProviders.delete(icon.name);
				});
			}
		});
	}
	appendIcons(icons: UmbIconDefinition[]) {
		this.#icons = [...this.#icons, ...icons];
	}
	/**
	 * @param {string} iconName - The name of the icon
	 * @returns {boolean} Always true; the icon is loaded asynchronously.
	 * @memberof UmbIconRegistry
	 */
	override acceptIcon(iconName: string): boolean {
		const iconProvider = this.provideIcon(iconName);
		this.#loadIcon(iconName, iconProvider);

		return true;
	}

	async #loadIcon(iconName: string, iconProvider: UUIIconHost): Promise<boolean> {
		await this.#init;
		const iconManifest = this.#icons.find((i: UmbIconDefinition) => i.name === iconName);
		// Icon not found, so lets add it to a list of unhandled requests.
		if (!iconManifest) {
			this.#unhandledProviders.set(iconName, iconProvider);
			return false;
		}

		try {
			const iconModule = await loadManifestPlainJs<UmbIconModule>(iconManifest.path);
			if (!iconModule) throw new Error(`Failed to load icon ${iconName}`);
			if (!iconModule.default) throw new Error(`Icon ${iconName} is missing a default export`);
			iconProvider.svg = iconManifest.mirrorInRtl ? withMirrorInRtl(iconModule.default) : iconModule.default;
		} catch (error: any) {
			console.error(`Failed to load icon ${iconName}`, error.message);
		}

		return true;
	}
}
