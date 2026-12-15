/* eslint-disable local-rules/enforce-umbraco-external-imports */
import { createImportMap } from './devops/importmap/index.js';
import { esbuildPlugin } from '@web/dev-server-esbuild';
import { playwrightLauncher } from '@web/test-runner-playwright';
import { importMapsPlugin } from '@web/dev-server-import-maps';

const mode = process.env.MODE || 'dev';
if (!['dev', 'prod'].includes(mode)) {
	throw new Error(`MODE must be "dev" or "prod", was "${mode}"`);
}

const silencedLogs = [
	'Lit is in dev mode.',
	'Multiple versions of Lit loaded.',
	'-- Extension of alias "',
	'Error: Failed to create extension api from alias',
	'Documentation: ',
	'Found an issue? https://github.com/mswjs/msw/issues',
	'Worker script URL:',
	'Worker scope:',
];

/** @type {import('@web/dev-server').DevServerConfig} */
export default {
	rootDir: '.',
	files: ['./src/**/*.test.ts', '!**/node_modules/**'],
	nodeResolve: { exportConditions: mode === 'dev' ? ['development'] : [], preferBuiltins: false, browser: false },
	browsers: [playwrightLauncher({ product: 'chromium' })],
	/* TODO: fix coverage report
	coverageConfig: {
		reporters: ['lcovonly', 'text-summary'],
	},
	*/
	plugins: [
		importMapsPlugin({
			inject: {
				importMap: createImportMap({
					rootDir: './src',
					additionalImports: {
						'@umbraco-cms/internal/test-utils': './utils/test-utils.ts',
						'@umbraco-cms/internal/mock-manager': './mocks/mock-manager.ts',
					},
					replaceModuleExtensions: true,
				}),
			},
		}),
		esbuildPlugin({ ts: true, tsconfig: './tsconfig.json', target: 'auto', json: true }),
	],
	filterBrowserLogs(log) {
		for (const arg of log.args) {
			if (typeof arg === 'string' && silencedLogs.some((l) => arg.includes(l))) {
				return false;
			}
		}
		return true;
	},
	// web-test-runner passes its config object as the second argument; only the dev config passes `true`.
	testRunnerHtml: (testFramework, devMode) =>
		`<html lang="en-us">
			<head>
				<meta charset="UTF-8" />
				<meta name="viewport" content="width=device-width, initial-scale=1.0" />
				<link rel="icon" type="image/svg+xml" href="src/assets/favicon.svg" />
				<title>Umbraco</title>
				<base href="/" />
				<script>
					window.__UMBRACO_TEST_RUN_A11Y_TEST = ${(devMode !== true).toString()};
					// TODO: remove with Web Test Runner; the tests use Vitest's hook names.
					window.beforeAll = (...args) => window.before(...args);
					window.afterAll = (...args) => window.after(...args);
				</script>
				<script src="/node_modules/msw/lib/iife/index.js"></script>
				<link rel="stylesheet" href="node_modules/@umbraco-ui/uui/dist/styles/uui-font.css">
				<link rel="stylesheet" href="node_modules/@umbraco-ui/uui/dist/styles/uui-text.css">
				<link rel="stylesheet" href="node_modules/@umbraco-ui/uui/dist/themes/light.css">
				<link rel="stylesheet" href="src/css/umb-css.css">
				<script type="module">
					// Initialize MSW first and wait for it to be ready before loading tests
					await import('/web-test-runner.index.ts');

					// Now load the rest of the modules
					await import('@umbraco-cms/backoffice/components');
					await import('element-internals-polyfill');
					await import('@umbraco-ui/uui');

					// Finally load the test framework
					await import('${testFramework}');
				</script>
			</head>
      <body>
      </body>
    </html>`,
};
