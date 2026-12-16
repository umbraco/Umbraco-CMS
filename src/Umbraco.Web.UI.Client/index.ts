import { manifests as mockSetManifests } from './mocks/data/sets/manifests.js';
import { getSelectedExampleNames } from './mocks/examples.js';
import { startMockServiceWorker } from './mocks/index.js';
import { umbMockManager } from './mocks/mock-manager.js';
import { UmbAppElement } from '@umbraco-cms/backoffice/app';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';

const exampleModules = import.meta.glob<Record<string, UmbExtensionManifest | Array<UmbExtensionManifest>>>(
	'./examples/*/index.ts',
);

function getExamplePaths(mockSet?: string): Array<string> {
	const mockSetExamples = mockSetManifests.find((manifest) => manifest.alias === mockSet)?.examples ?? [];
	const names = [...getSelectedExampleNames(), ...mockSetExamples];
	const paths = [import.meta.env.VITE_EXAMPLE_PATH, ...names.map((name) => `examples/${name}`)];
	return [...new Set(paths.filter(Boolean))];
}

/**
 *
 */
async function bootstrap() {
	if (import.meta.env.VITE_UMBRACO_USE_MSW === 'on' && window.self !== window.top) {
		const { renderPreviewPlaceholder } = await import('./mocks/preview-placeholder.js');
		if (renderPreviewPlaceholder()) return;
	}

	const appElement = new UmbAppElement();
	appElement.backofficePath = '/';

	let mockSet: string | undefined;
	if (import.meta.env.VITE_UMBRACO_USE_MSW === 'on') {
		appElement.bypassAuth = true;

		// Only the mock set switcher stores a pick, and it is only registered in development mode.
		const pickedMockSet = import.meta.env.MODE === 'development' ? localStorage.getItem('umb:mockSet') : null;
		mockSet = pickedMockSet || import.meta.env.VITE_MOCK_SET || 'multiBrandClothingShop';
		await startMockServiceWorker({
			mockSet,
			useCustomServiceWorker: true,
		});

		umbExtensionsRegistry.registerMany(umbMockManager.getDataSet().manifests ?? []);

		// Register mock set switcher header app
		// TODO: implement for the static build too. We need to be able load the mock sets
		if (import.meta.env.MODE === 'development') {
			const { manifests } = await import('./mocks/backoffice-extensions/manifests.js');
			umbExtensionsRegistry.registerMany(manifests);
		}
	} else {
		appElement.serverUrl = import.meta.env.VITE_UMBRACO_API_URL;
	}

	document.body.append(appElement);

	// Example injector:
	const examplePaths = getExamplePaths(mockSet);
	Promise.allSettled(
		examplePaths.map(async (path) => {
			const load = exampleModules[`./${path}/index.ts`];
			if (!load) throw new Error(`No example found at "${path}"`);
			const js = await load();
			if (js) {
				Object.keys(js).forEach((key) => {
					const value = js[key];

					if (Array.isArray(value)) {
						umbExtensionsRegistry.registerMany(value);
					} else if (typeof value === 'object') {
						umbExtensionsRegistry.register(value);
					}
				});
			}
		}),
	).then((results) => {
		results.forEach((result, index) => {
			if (result.status === 'rejected') {
				console.warn(`Example "${examplePaths[index]}" failed to load`, result.reason);
			}
		});
	});
	//#endregion
}

bootstrap();
