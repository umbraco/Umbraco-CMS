import { readFileSync } from 'node:fs';
import { relative } from 'node:path';
import { fileURLToPath } from 'node:url';
import { configDefaults, defineConfig } from 'vitest/config';
import { playwright } from '@vitest/browser-playwright';

const fromRoot = (path: string) => fileURLToPath(new URL(path, import.meta.url));

// Every file resolves the tsconfig paths, like the import map does at runtime; vite-tsconfig-paths skips files outside `include`.
const tsconfig = readFileSync(fromRoot('./tsconfig.json'), 'utf8');
const paths: Record<string, Array<string>> = JSON.parse(tsconfig.slice(tsconfig.indexOf('{'))).compilerOptions.paths;
const pathAliases = Object.entries(paths).map(([find, [replacement]]) => ({
	find: new RegExp(`^${find.replace(/[.*+?^${}()|[\]\\/]/g, '\\$&')}$`),
	replacement: fromRoot(replacement),
}));

// TODO: delete or restore these; every test in them is commented out, and Vitest fails a file without tests.
const commentedOutTestFiles = [
	'src/packages/core/icon-registry/icon-picker-modal/icon-picker-modal.test.ts',
	'src/packages/core/section/components/input-section/input-section.test.ts',
	'src/packages/core/section/section-picker-modal/section-picker.test.ts',
	'src/packages/markdown-editor/property-editors/markdown-editor/property-editor-ui-markdown-editor.test.ts',
	'src/packages/publish-cache/dashboard-published-status.test.ts',
	'src/packages/settings/welcome/settings-welcome-dashboard.test.ts',
	'src/packages/telemetry/dashboard-telemetry.test.ts',
	'src/packages/user/user-group/components/input-user-group/user-group-input.test.ts',
	'src/packages/user/user-group/modals/user-group-picker/user-group-picker-modal.test.ts',
	'src/packages/user/user/workspace/user/user-workspace.test.ts',
];

// Real keyboard and pointer input goes to whichever test frame has focus, so these run alone, after the rest.
const interactionTestFiles = [
	'src/packages/core/modal/component/persistent-modal-dialog.element.test.ts',
	'src/packages/log-viewer/components/donut-chart/donut-chart.element.test.ts',
	'src/packages/media/media/components/input-image-cropper/image-cropper-field.element.test.ts',
];

// Unhandled errors that Web Test Runner never reported, as it ignores unhandled rejections; any other fails the run.
// TODO: fix each cause and remove its entry.
const knownUnhandledErrors: Array<{ message: RegExp; file?: string }> = [
	// A context lookup still pending when its host is removed, as happens when fixtures are torn down.
	{ message: /^Context (request was cancelled, host was disconnected|could not be found)\./ },
	{
		file: 'src/packages/core/tree/default/default-tree.element.test.ts',
		message: /this\._api\.loadTree is not a function/,
	},
	{
		file: 'src/packages/documents/documents/components/document-picker-browser/document-picker-browser.element.test.ts',
		message: /Cannot read properties of undefined \(reading 'byUnique'\)/,
	},
	{
		file: 'src/packages/documents/documents/components/input-document/input-document.context.test.ts',
		message: /_subject is undefined/,
	},
	{
		file: 'src/packages/members/member/components/member-picker-modal/member-picker-modal.element.test.ts',
		message: /^Value cannot be undefined$/,
	},
	{
		file: 'src/packages/tiptap/property-editors/tiptap-rte/property-editor-ui-tiptap.test.ts',
		message: /^Schema is missing its top node type \('doc'\)$/,
	},
];

const silencedLogs = [
	'Lit is in dev mode.',
	'Multiple versions of Lit loaded.',
	'-- Extension of alias "',
	'Error: Failed to create extension api from alias',
	'Documentation: ',
	'Found an issue? https://github.com/mswjs/msw/issues',
	'Worker script URL:',
	'Worker scope:',
	'[MSW] Using mock data set: "default"',
];

export default defineConfig({
	resolve: {
		alias: [
			...pathAliases,
			// TODO: remove once every test file imports from vitest and @open-wc/testing-helpers directly.
			{ find: /^@open-wc\/testing$/, replacement: fromRoot('./utils/open-wc-testing.vitest.ts') },
			{ find: /^\/__web-dev-server__web-socket\.js$/, replacement: fromRoot('./utils/vitest/wtr-socket-stub.ts') },
		],
	},
	define: {
		__UMB_TEST_RUN_A11Y__: JSON.stringify(process.env.UMB_TEST_A11Y !== 'off'),
	},
	test: {
		globals: true,
		projects: [
			{
				extends: true,
				test: {
					name: 'unit',
					include: ['src/**/*.test.ts'],
					exclude: [...configDefaults.exclude, ...commentedOutTestFiles, ...interactionTestFiles],
				},
			},
			{
				extends: true,
				test: {
					name: 'interaction',
					include: interactionTestFiles,
					fileParallelism: false,
					sequence: { groupOrder: 1 },
				},
			},
		],
		setupFiles: ['./vitest.setup.ts'],
		browser: {
			enabled: true,
			provider: playwright(),
			instances: [{ browser: 'chromium' }],
			headless: true,
		},
		onConsoleLog: (log) => (silencedLogs.some((silenced) => log.includes(silenced)) ? false : undefined),
		onUnhandledError: (error) => {
			const file = error.VITEST_TEST_PATH ? relative(fromRoot('.'), error.VITEST_TEST_PATH) : undefined;
			const known = knownUnhandledErrors.some(
				(entry) => entry.message.test(error.message) && (!entry.file || entry.file === file),
			);
			return known ? false : undefined;
		},
	},
});
