import { UmbLocalizationRegistry } from './localization.registry.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { umbLocalizationManager } from '@umbraco-cms/backoffice/localization-api';
import type { ManifestLocalization } from '../extensions/localization.extension.js';

//#region Localizations
const englishUk: ManifestLocalization = {
	type: 'localization',
	alias: 'test.en',
	name: 'Test English (UK)',
	weight: 100,
	meta: {
		culture: 'en',
		direction: 'ltr',
		localizations: {
			general: {
				color: 'Colour',
			},
		},
	},
};

const english: ManifestLocalization = {
	type: 'localization',
	alias: 'test.en-us',
	name: 'Test English (US)',
	weight: 100,
	meta: {
		culture: 'en-us',
		direction: 'ltr',
		localizations: {
			general: {
				color: 'Color',
				close: 'Close',
				logout: 'Log out',
				withInlineToken: '{0} {1}',
				withInlineTokenLegacy: '%0% %1%',
				numUsersSelected: (count: number) => {
					if (count === 0) return 'No users selected';
					if (count === 1) return 'One user selected';
					return `${count} users selected`;
				},
			},
		},
	},
};

const englishOverride: ManifestLocalization = {
	type: 'localization',
	alias: 'test.en.override',
	name: 'Test English',
	weight: 0,
	meta: {
		culture: 'en-us',
		localizations: {
			general: {
				close: 'Close 2',
				overridden: 'Overridden',
			},
		},
	},
};

// This is a factory function that returns the localization object.
const englishAsyncFactory = async () => {
	await aTimeout(100); // Simulate async loading
	return {
		// Simulate a JS module that exports a localization object.
		default: {
			general: {
				close: 'Close Async',
				overridden: 'Overridden Async',
			},
		},
	};
};

const englishAsyncOverride: ManifestLocalization = {
	type: 'localization',
	alias: 'test.en.async-override',
	name: 'Test English Async Override',
	weight: -100,
	meta: {
		culture: 'en-us',
	},
	js: englishAsyncFactory,
};

const danish: ManifestLocalization = {
	type: 'localization',
	alias: 'test.da',
	name: 'Test Danish',
	meta: {
		culture: 'da',
		localizations: {
			general: {
				close: 'Luk',
				notOnRegional: 'Not on regional',
			},
		},
	},
};

const danishRegional: ManifestLocalization = {
	type: 'localization',
	alias: 'test.da-DK',
	name: 'Test Danish (Denmark)',
	meta: {
		culture: 'da-dk',
		localizations: {
			general: {
				close: 'Luk',
			},
		},
	},
};
//#endregion

describe('UmbLocalizeController', () => {
	umbExtensionsRegistry.registerMany([englishUk, english, danish, danishRegional]);

	let registry: UmbLocalizationRegistry;

	beforeEach(async () => {
		registry = new UmbLocalizationRegistry(umbExtensionsRegistry);
		registry.loadLanguage(english.meta.culture);
		await aTimeout(0);
	});

	afterEach(() => {
		registry.localizations.clear();
		registry.destroy();
	});

	it('should register into the localization manager', async () => {
		expect(registry.localizations.size).to.equal(2, 'Should have registered the 2 original iso codes (en, en-us)');

		// Register an additional language to test the registry.
		registry.loadLanguage(danish.meta.culture);
		await aTimeout(0);
		expect(registry.localizations.size).to.equal(3, 'Should have registered the 3rd language (da)');
	});

	it('should set the manager language and document direction', async () => {
		expect(umbLocalizationManager.documentLanguage).to.equal(english.meta.culture);
		expect(document.documentElement.dir).to.equal(english.meta.direction);
	});

	it('should load translations for the current language', async () => {
		expect(registry.localizations.has(english.meta.culture)).to.be.true;

		const current = registry.localizations.get(english.meta.culture);
		expect(current).to.have.property('general_close', 'Close'); // Also tests that the translation is flattened.
		expect(current).to.have.property('general_logout', 'Log out');
	});

	it('should override translations with extensions of the same culture', async () => {
		umbExtensionsRegistry.register(englishOverride);

		await aTimeout(0);

		const current = registry.localizations.get(englishOverride.meta.culture);
		expect(current).to.have.property(
			'general_close',
			'Close 2',
			'Should have overridden the close (from first language)',
		);
		expect(current).to.have.property('general_logout', 'Log out', 'Should not have overridden the logout');

		umbExtensionsRegistry.unregister(englishOverride.alias);
	});

	it('should load translations based on weight (lowest weight overrides)', async () => {
		// set weight to 200, so it will not override the existing translation
		const englishOverrideLowWeight = { ...englishOverride, weight: 200 } satisfies ManifestLocalization;
		umbExtensionsRegistry.register(englishOverrideLowWeight);
		await aTimeout(0);

		let current = registry.localizations.get(englishOverrideLowWeight.meta.culture);
		expect(current).to.have.property(
			'general_close',
			'Close',
			'Should not have overridden the close (from first language)',
		);
		expect(current).to.have.property('general_overridden', 'Overridden', 'Should be able to register its own keys');

		// Now register a new async override with a lower weight
		umbExtensionsRegistry.register(englishAsyncOverride);
		await aTimeout(200); // Wait for the async override to load
		current = registry.localizations.get(englishOverrideLowWeight.meta.culture);
		expect(current).to.have.property(
			'general_close',
			'Close Async',
			'(async) Should have overridden the close (from first language)',
		);
		expect(current).to.have.property(
			'general_overridden',
			'Overridden Async',
			'(async) Should have overridden the overridden',
		);

		umbExtensionsRegistry.unregister(englishOverrideLowWeight.alias);
		umbExtensionsRegistry.unregister(englishAsyncOverride.alias);
	});

	it('should be able to switch to the fallback language', async () => {
		// Verify that the manager language and document direction is set correctly to the default language
		expect(umbLocalizationManager.documentLanguage).to.equal(english.meta.culture);
		expect(document.documentElement.dir).to.equal(english.meta.direction);

		// Switch to the fallback language, which is the UK version of English
		registry.loadLanguage('en');
		await aTimeout(0);

		expect(umbLocalizationManager.documentLanguage).to.equal('en-gb');
		expect(document.documentElement.dir).to.equal('ltr');

		const current = registry.localizations.get(englishUk.meta.culture);
		expect(current).to.have.property('general_color', 'Colour');

		// And switch back again
		registry.loadLanguage('en-us');
		await aTimeout(0);

		expect(umbLocalizationManager.documentLanguage).to.equal('en-us');
		expect(document.documentElement.dir).to.equal('ltr');

		const newCurrent = registry.localizations.get(english.meta.culture);
		expect(newCurrent).to.have.property('general_color', 'Color');
	});

	it('should load a new language', async () => {
		registry.loadLanguage(danish.meta.culture);

		await aTimeout(0);

		// Check that the new language is loaded.
		expect(registry.localizations.has(danish.meta.culture)).to.be.true;

		// Check that the new language has the correct translations.
		const current = registry.localizations.get(danish.meta.culture);
		expect(current).to.have.property('general_close', 'Luk');
	});

	it('should load translations for the current language and regional', async () => {
		// Load the regional language.
		registry.loadLanguage(danishRegional.meta.culture);
		await aTimeout(0);

		// Check that both the regional and the base language is loaded.
		expect(registry.localizations.has(danishRegional.meta.culture), 'expected "da-dk" to be present').to.be.true;
		expect(registry.localizations.has(danish.meta.culture), 'expected "da" to be present').to.be.true;
	});
});

describe('UmbLocalizationRegistry initialization', () => {
	// The fixture extensions are registered when the suite above runs; they are global
	// to the extension registry, so they are already available here too.
	let registry: UmbLocalizationRegistry;

	afterEach(() => {
		registry?.destroy();
		umbLocalizationManager.localizations.clear();
	});

	it('loads the language a host element passes via loadLanguage()', async () => {
		registry = new UmbLocalizationRegistry(umbExtensionsRegistry);
		registry.loadLanguage('da-dk');
		await aTimeout(0);

		expect(registry.localizations.has('da-dk'), 'expected the requested locale to be loaded').to.be.true;
	});

	it('always loads the English fallback dictionary alongside the active language', async () => {
		registry = new UmbLocalizationRegistry(umbExtensionsRegistry);
		registry.loadLanguage('da-dk');
		await aTimeout(0);

		expect(registry.localizations.has('da-dk'), 'expected active "da-dk" to be loaded').to.be.true;
		expect(registry.localizations.has('en'), 'expected fallback "en" to be loaded').to.be.true;
	});

	it('starts on the default culture when no host has called loadLanguage', async () => {
		registry = new UmbLocalizationRegistry(umbExtensionsRegistry);
		await aTimeout(0);

		expect(registry.localizations.has('en'), 'expected default "en" to be loaded').to.be.true;
	});

	it('falls back to the default culture when loadLanguage is called with empty or invalid input', async () => {
		registry = new UmbLocalizationRegistry(umbExtensionsRegistry);
		registry.loadLanguage('');
		await aTimeout(0);

		expect(registry.localizations.has('en'), 'expected default "en" to be loaded').to.be.true;
	});
});

describe('UmbLocalizationRegistry formatting locale', () => {
	let registry: UmbLocalizationRegistry;

	beforeEach(() => {
		registry = new UmbLocalizationRegistry(umbExtensionsRegistry);
	});

	afterEach(() => {
		registry.destroy();
		umbLocalizationManager.localizations.clear();
	});

	it('corrects a language whose default region does not match the dictionary we ship', async () => {
		registry.loadLanguage('en');
		await aTimeout(0);

		expect(umbLocalizationManager.documentLanguage).to.equal('en-gb');
	});

	it('still resolves terms from the dictionary registered under the requested culture', async () => {
		registry.loadLanguage('en');
		await aTimeout(0);

		expect(registry.localizations.get('en')).to.have.property('general_color', 'Colour');
	});

	it('keeps a region requested by the consumer', async () => {
		registry.loadLanguage('en-US');
		await aTimeout(0);

		expect(umbLocalizationManager.documentLanguage).to.equal('en-us');
	});

	it('keeps a requested region that has no dictionary of its own', async () => {
		registry.loadLanguage('en-AU');
		await aTimeout(0);

		expect(umbLocalizationManager.documentLanguage).to.equal('en-au');
	});

	it('leaves a language with no correction on the requested locale', async () => {
		registry.loadLanguage('da');
		await aTimeout(0);

		expect(umbLocalizationManager.documentLanguage).to.equal('da');
	});

	it('corrects a bare en when switching from an explicitly requested region', async () => {
		registry.loadLanguage('en-GB');
		await aTimeout(0);
		expect(umbLocalizationManager.documentLanguage).to.equal('en-gb');

		registry.loadLanguage('en');
		await aTimeout(0);

		expect(umbLocalizationManager.documentLanguage).to.equal('en-gb');
	});
});

describe('UmbLocalizationRegistry superseded loads', () => {
	const slowAlias = 'Umb.Test.Localization.Slow.Finnish';
	const rtlAlias = 'Umb.Test.Localization.Hebrew';
	const registries: Array<UmbLocalizationRegistry> = [];
	let releaseSlowLoad: () => void;

	beforeEach(() => {
		const slowLoad = new Promise<void>((resolve) => (releaseSlowLoad = resolve));
		umbExtensionsRegistry.register({
			type: 'localization',
			alias: slowAlias,
			name: 'Test Finnish (slow to load)',
			meta: { culture: 'fi' },
			js: () => slowLoad.then(() => ({ default: { general: { color: 'Väri' } } })),
		} as ManifestLocalization);
		umbExtensionsRegistry.register({
			type: 'localization',
			alias: rtlAlias,
			name: 'Test Hebrew',
			meta: { culture: 'he', direction: 'rtl', localizations: { general: { color: 'צבע' } } },
		} as ManifestLocalization);
	});

	afterEach(() => {
		releaseSlowLoad();
		registries.forEach((registry) => registry.destroy());
		registries.length = 0;
		umbExtensionsRegistry.unregister(slowAlias);
		umbExtensionsRegistry.unregister(rtlAlias);
		umbLocalizationManager.localizations.clear();
		document.documentElement.dir = 'ltr';
	});

	function createRegistry() {
		const registry = new UmbLocalizationRegistry(umbExtensionsRegistry);
		registries.push(registry);
		return registry;
	}

	it('does not apply a load that finishes after the registry was destroyed', async () => {
		const destroyed = createRegistry();
		destroyed.loadLanguage('fi');
		await aTimeout(0);
		destroyed.destroy();

		createRegistry().loadLanguage('en');
		await aTimeout(0);

		releaseSlowLoad();
		await aTimeout(0);

		expect(umbLocalizationManager.documentLanguage).to.equal('en-gb');
	});

	it('does not apply a load that finishes after a newer language was selected', async () => {
		const registry = createRegistry();
		registry.loadLanguage('fi');
		await aTimeout(0);
		registry.loadLanguage('he');
		await aTimeout(0);
		expect(document.documentElement.dir, 'the newer language is applied').to.equal('rtl');

		releaseSlowLoad();
		await aTimeout(0);

		expect(document.documentElement.dir).to.equal('rtl');
		expect(umbLocalizationManager.documentLanguage).to.equal('he');
	});
});

describe('UmbLocalizationRegistry with a failing extension', () => {
	const broken: ManifestLocalization = {
		type: 'localization',
		alias: 'test.en-us.broken',
		name: 'Test English (US) Broken',
		weight: 50,
		meta: {
			culture: 'en-us',
			localizations: {
				general: {
					fromBrokenInline: 'Inline from broken',
				},
			},
		},
		js: () => Promise.reject(new TypeError('Failed to fetch dynamically imported module')),
	};

	let registry: UmbLocalizationRegistry;
	let originalConsoleError: typeof console.error;
	let loggedErrors: unknown[][];

	beforeEach(() => {
		originalConsoleError = console.error;
		loggedErrors = [];
		console.error = (...args: unknown[]) => loggedErrors.push(args);
		umbExtensionsRegistry.register(broken);
		registry = new UmbLocalizationRegistry(umbExtensionsRegistry);
	});

	afterEach(() => {
		registry.destroy();
		umbExtensionsRegistry.unregister(broken.alias);
		umbLocalizationManager.localizations.clear();
		console.error = originalConsoleError;
	});

	it('still registers the dictionaries of the other extensions', async () => {
		registry.loadLanguage('en-us');
		await aTimeout(0);

		expect(registry.localizations.get('en-us')).to.have.property('general_close', 'Close');
		expect(registry.localizations.get('en')).to.have.property('general_color', 'Colour');
	});

	it('keeps the inline localizations of the failing extension', async () => {
		registry.loadLanguage('en-us');
		await aTimeout(0);

		expect(registry.localizations.get('en-us')).to.have.property('general_fromBrokenInline', 'Inline from broken');
	});

	it('logs the alias of the failing extension', async () => {
		registry.loadLanguage('en-us');
		await aTimeout(0);

		expect(loggedErrors.some(([message]) => String(message).includes(broken.alias))).to.be.true;
	});

	it('still loads a language requested afterwards', async () => {
		registry.loadLanguage('en-us');
		await aTimeout(0);

		registry.loadLanguage('da');
		await aTimeout(0);

		expect(registry.localizations.get('da')).to.have.property('general_close', 'Luk');
	});
});

describe('UmbLocalizationRegistry document direction', () => {
	const arabic: ManifestLocalization = {
		type: 'localization',
		alias: 'Umb.Test.Localization.Arabic',
		name: 'Test Arabic',
		meta: { culture: 'ar', direction: 'rtl', localizations: { general: { color: 'لون' } } },
	};
	const arabicPackage: ManifestLocalization = {
		type: 'localization',
		alias: 'Umb.Test.Localization.Arabic.Package',
		name: 'Test Arabic (package)',
		weight: 50,
		meta: { culture: 'ar', localizations: { myPackage: { title: 'عنوان' } } },
	};
	const arabicEgypt: ManifestLocalization = {
		type: 'localization',
		alias: 'Umb.Test.Localization.Arabic.Egypt',
		name: 'Test Arabic (Egypt)',
		meta: { culture: 'ar-eg', localizations: { general: { color: 'لون' } } },
	};
	let registry: UmbLocalizationRegistry;

	beforeEach(() => {
		umbExtensionsRegistry.register(arabic);
		registry = new UmbLocalizationRegistry(umbExtensionsRegistry);
	});

	afterEach(() => {
		registry.destroy();
		umbExtensionsRegistry.unregister(arabic.alias);
		umbExtensionsRegistry.unregister(arabicPackage.alias);
		umbExtensionsRegistry.unregister(arabicEgypt.alias);
		umbLocalizationManager.localizations.clear();
		document.documentElement.dir = 'ltr';
	});

	it('should keep the direction declared for a language when a lower-weight extension declares none', async () => {
		umbExtensionsRegistry.register(arabicPackage);
		registry.loadLanguage('ar');
		await aTimeout(0);

		expect(registry.localizations.get('ar')).to.have.property('myPackage_title', 'عنوان');
		expect(document.documentElement.dir).to.equal('rtl');
	});

	it('should let a lower-weight extension that declares a direction override it', async () => {
		umbExtensionsRegistry.register({ ...arabicPackage, meta: { ...arabicPackage.meta, direction: 'ltr' } });
		registry.loadLanguage('ar');
		await aTimeout(0);

		expect(document.documentElement.dir).to.equal('ltr');
	});

	it('should keep the direction declared for a language when its regional extension declares none', async () => {
		umbExtensionsRegistry.register(arabicEgypt);
		registry.loadLanguage('ar-eg');
		await aTimeout(0);

		expect(umbLocalizationManager.documentLanguage).to.equal('ar-eg');
		expect(document.documentElement.dir).to.equal('rtl');
	});
});
