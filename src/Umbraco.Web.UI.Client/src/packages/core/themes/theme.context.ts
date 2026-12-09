import { UMB_THEME_AUTO_ALIAS } from './constants.js';
import type { ManifestTheme, UmbThemeColorScheme } from './theme.extension.js';
import { loadManifestPlainCss } from '@umbraco-cms/backoffice/extension-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UmbContextBase } from '@umbraco-cms/backoffice/class-api';
import { UmbContextToken } from '@umbraco-cms/backoffice/context-api';
import { UmbBasicState, UmbStringState } from '@umbraco-cms/backoffice/observable-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbObserverController } from '@umbraco-cms/backoffice/observable-api';

const LOCAL_STORAGE_KEY = 'umb-theme-alias';

export class UmbThemeContext extends UmbContextBase {
	#theme = new UmbStringState(UMB_THEME_AUTO_ALIAS);
	#themeObserver?: UmbObserverController<ManifestTheme[]>;
	#themeManifest?: ManifestTheme;

	/**
	 * The currently active theme alias.
	 */
	public readonly theme = this.#theme.asObservable();

	#colorScheme = new UmbBasicState<UmbThemeColorScheme>('light');
	/**
	 * The color scheme accordingly to the presented theme.
	 */
	public readonly colorScheme = this.#colorScheme.asObservable();

	#mediaQueryList?: MediaQueryList;
	#mediaQueryListener = () =>
		this.#colorScheme.setValue(
			this.#mediaQueryList?.matches ? (this.#themeManifest?.meta?.colorScheme ?? 'light') : 'light',
		);

	#styleElement: HTMLLinkElement | HTMLStyleElement | null = null;

	constructor(host: UmbControllerHost) {
		super(host, UMB_THEME_CONTEXT);

		this.#applyTheme(localStorage.getItem(LOCAL_STORAGE_KEY) || UMB_THEME_AUTO_ALIAS);
	}

	#trackColorScheme(theme?: ManifestTheme) {
		this.#mediaQueryList?.removeEventListener('change', this.#mediaQueryListener);
		this.#mediaQueryList = undefined;
		this.#themeManifest = theme;

		if (theme?.meta?.mediaQuery) {
			this.#mediaQueryList = window.matchMedia(theme.meta.mediaQuery);
			this.#mediaQueryList.addEventListener('change', this.#mediaQueryListener);
			this.#mediaQueryListener();
		} else {
			this.#colorScheme.setValue(theme?.meta?.colorScheme ?? 'light');
		}
	}

	/**
	 * Applies and stores the theme with the given alias. A falsy alias clears the stored choice and applies the default theme.
	 * @param {string} themeAlias - The alias of the theme to apply.
	 */
	public setThemeByAlias(themeAlias: string) {
		if (themeAlias) {
			localStorage.setItem(LOCAL_STORAGE_KEY, themeAlias);
		} else {
			localStorage.removeItem(LOCAL_STORAGE_KEY);
		}
		this.#applyTheme(themeAlias || UMB_THEME_AUTO_ALIAS);
	}

	#applyTheme(themeAlias: string) {
		this.#theme.setValue(themeAlias);

		this.#themeObserver?.destroy();
		this.#themeObserver = this.observe(
			umbExtensionsRegistry.byTypeAndFilter('theme', (extension) => extension.alias === themeAlias),
			async (themes) => {
				const theme = themes[0];
				this.#trackColorScheme(theme);
				if (theme?.css) {
					await this.#attachTheme(theme);
					return;
				}
				// Keep the stored alias: a theme without CSS is still a choice, and package themes may register later.
				this.#detachTheme();
			},
		);
	}

	async #attachTheme(theme: ManifestTheme) {
		this.#styleElement?.remove();
		if (typeof theme.css === 'function') {
			this.#styleElement = document.createElement('style') as HTMLStyleElement;
			// We store the current style element so we can check if it has been replaced by another theme in between.
			const currentStyleEl = this.#styleElement;
			currentStyleEl.setAttribute('type', 'text/css');
			if (theme.meta?.mediaQuery) currentStyleEl.setAttribute('media', theme.meta.mediaQuery);

			const result = await loadManifestPlainCss(theme.css);
			// Checking that this is still our styleElement, it has not been replaced with another theme in between.
			if (result && currentStyleEl === this.#styleElement) {
				currentStyleEl.appendChild(document.createTextNode(result));
				document.head.appendChild(currentStyleEl);
			}
		} else if (typeof theme.css === 'string') {
			this.#styleElement = document.createElement('link');
			this.#styleElement.setAttribute('rel', 'stylesheet');
			this.#styleElement.setAttribute('href', theme.css);
			if (theme.meta?.mediaQuery) this.#styleElement.setAttribute('media', theme.meta.mediaQuery);
			document.head.appendChild(this.#styleElement);
		}
	}

	#detachTheme() {
		this.#styleElement?.remove();
		this.#styleElement?.childNodes.forEach((node) => node.remove());
		this.#styleElement?.setAttribute('href', '');
		this.#styleElement = null;
	}

	override destroy(): void {
		this.#mediaQueryList?.removeEventListener('change', this.#mediaQueryListener);
		this.#mediaQueryList = undefined;
		this.#themeManifest = undefined;
		this.#styleElement?.remove();
		this.#styleElement = null;
		super.destroy();
	}
}

export const UMB_THEME_CONTEXT = new UmbContextToken<UmbThemeContext>('umbThemeContext');

// Default export to enable this as a globalContext extension js:
export default UmbThemeContext;
