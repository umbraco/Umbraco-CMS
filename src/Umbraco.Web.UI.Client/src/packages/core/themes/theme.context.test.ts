import { UMB_THEME_AUTO_ALIAS, UMB_THEME_LIGHT_ALIAS } from './constants.js';
import { UmbThemeContext } from './theme.context.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';

const LOCAL_STORAGE_KEY = 'umb-theme-alias';
const TEST_THEME_ALIAS = 'Umb.Test.Theme.Custom';
const TEST_THEME_NO_CSS_ALIAS = 'Umb.Test.Theme.NoCss';
const TEST_THEME_MEDIA_ALIAS = 'Umb.Test.Theme.Media';

function currentTheme(context: UmbThemeContext) {
	let value: string | undefined;
	context.theme.subscribe((alias) => (value = alias)).unsubscribe();
	return value;
}

@customElement('umb-test-theme-context-host')
class UmbTestControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbThemeContext', () => {
	let hostElement: UmbTestControllerHostElement;
	let context: UmbThemeContext | undefined;

	beforeEach(() => {
		hostElement = new UmbTestControllerHostElement();
		document.body.appendChild(hostElement);
	});

	afterEach(() => {
		context?.destroy();
		context = undefined;
		umbExtensionsRegistry.unregister(TEST_THEME_ALIAS);
		umbExtensionsRegistry.unregister(TEST_THEME_NO_CSS_ALIAS);
		umbExtensionsRegistry.unregister(TEST_THEME_MEDIA_ALIAS);
		localStorage.removeItem(LOCAL_STORAGE_KEY);
		document.head.querySelectorAll('link[href="/test-theme.css"]').forEach((link) => link.remove());
		hostElement.remove();
	});

	it('keeps the stored theme when the theme is registered after the context is created', () => {
		localStorage.setItem(LOCAL_STORAGE_KEY, TEST_THEME_ALIAS);
		context = new UmbThemeContext(hostElement);

		expect(localStorage.getItem(LOCAL_STORAGE_KEY)).to.equal(TEST_THEME_ALIAS);

		umbExtensionsRegistry.register({
			type: 'theme',
			alias: TEST_THEME_ALIAS,
			name: 'Test Theme',
			css: '/test-theme.css',
		});

		expect(localStorage.getItem(LOCAL_STORAGE_KEY)).to.equal(TEST_THEME_ALIAS);
		expect(document.head.querySelector('link[href="/test-theme.css"]')).to.not.be.null;
	});

	it('keeps the stored theme when the registered theme has no CSS', () => {
		umbExtensionsRegistry.register({
			type: 'theme',
			alias: TEST_THEME_NO_CSS_ALIAS,
			name: 'Test Theme Without CSS',
		});
		localStorage.setItem(LOCAL_STORAGE_KEY, TEST_THEME_NO_CSS_ALIAS);
		context = new UmbThemeContext(hostElement);

		expect(localStorage.getItem(LOCAL_STORAGE_KEY)).to.equal(TEST_THEME_NO_CSS_ALIAS);
	});

	it('forgets the stored theme when the theme is cleared', () => {
		localStorage.setItem(LOCAL_STORAGE_KEY, TEST_THEME_ALIAS);
		context = new UmbThemeContext(hostElement);

		context.setThemeByAlias('');

		expect(localStorage.getItem(LOCAL_STORAGE_KEY)).to.be.null;
		expect(currentTheme(context)).to.equal(UMB_THEME_AUTO_ALIAS);
	});

	it('applies the default theme without storing it when no theme is stored', () => {
		context = new UmbThemeContext(hostElement);

		expect(currentTheme(context)).to.equal(UMB_THEME_AUTO_ALIAS);
		expect(localStorage.getItem(LOCAL_STORAGE_KEY)).to.be.null;
	});

	it('keeps a picked theme without CSS after a reload', () => {
		context = new UmbThemeContext(hostElement);
		context.setThemeByAlias(UMB_THEME_LIGHT_ALIAS);
		context.destroy();

		context = new UmbThemeContext(hostElement);

		expect(currentTheme(context)).to.equal(UMB_THEME_LIGHT_ALIAS);
	});

	it('applies the media query of a theme to its stylesheet', () => {
		umbExtensionsRegistry.register({
			type: 'theme',
			alias: TEST_THEME_MEDIA_ALIAS,
			name: 'Test Theme With Media Query',
			css: '/test-theme.css',
			meta: { mediaQuery: '(prefers-color-scheme: dark)' },
		});
		context = new UmbThemeContext(hostElement);

		context.setThemeByAlias(TEST_THEME_MEDIA_ALIAS);

		expect(document.head.querySelector('link[href="/test-theme.css"]')?.getAttribute('media')).to.equal(
			'(prefers-color-scheme: dark)',
		);
	});
});
