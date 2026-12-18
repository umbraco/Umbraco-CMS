import { readFileSync } from 'node:fs';
import { availableParallelism } from 'node:os';
import { relative } from 'node:path';
import { fileURLToPath } from 'node:url';
import { configDefaults, defineConfig } from 'vitest/config';
import { playwright } from '@vitest/browser-playwright';

const fromRoot = (path: string) => fileURLToPath(new URL(path, import.meta.url));

// Every file resolves the tsconfig paths, like the import map does at runtime; vite-tsconfig-paths skips files outside `include`.
const tsconfig = readFileSync(fromRoot('./tsconfig.json'), 'utf8');
const paths: Record<string, Array<string>> = JSON.parse(tsconfig.slice(tsconfig.indexOf('{'))).compilerOptions.paths;
const escapeRegExp = (text: string) => text.replace(/[.*+?^${}()|[\]\\/]/g, String.raw`\$&`);
const pathAliases = Object.entries(paths).map(([find, [replacement]]) => ({
	find: new RegExp(`^${escapeRegExp(find)}$`),
	replacement: fromRoot(replacement),
}));

// Real keyboard and pointer input goes to whichever test frame has focus, so these run alone, after the rest.
const interactionTestFiles = [
	'src/packages/core/modal/component/persistent-modal-dialog.element.test.ts',
	'src/packages/log-viewer/components/donut-chart/donut-chart.element.test.ts',
	'src/packages/media/media/components/input-image-cropper/image-cropper-field.element.test.ts',
];

// Unhandled errors that Web Test Runner never reported, as it ignores unhandled rejections; any other fails the run.
const knownUnhandledErrors: Array<{ message: RegExp; file?: string }> = [
	// A context lookup still pending when its host is removed during fixture teardown; which files hit it varies between runs.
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
	// The code editor is removed while Monaco loads, so its container is gone when the editor is created.
	{
		file: 'src/packages/code-editor/components/code-editor.test.ts',
		message: /^Container not found$/,
	},
	{
		file: 'src/packages/markdown-editor/property-editors/markdown-editor/property-editor-ui-markdown-editor.test.ts',
		message: /^Container not found$/,
	},
	{
		file: 'src/packages/members/member/components/member-picker-modal/member-picker-modal.element.test.ts',
		message: /^Value cannot be undefined$/,
	},
	{
		file: 'src/packages/tiptap/property-editors/tiptap-rte/property-editor-ui-tiptap.test.ts',
		message: /^Schema is missing its top node type \('doc'\)$/,
	},
	{
		file: 'src/packages/block/block-list/context/block-list-manager.context.test.ts',
		message: /Cannot read properties of undefined \(reading 'read'\)/,
	},
	{
		file: 'src/packages/block/block/workspace/context/block-workspace.context.test.ts',
		message: /Cannot read properties of undefined \(reading 'read'\)/,
	},
	{
		file: 'src/packages/documents/documents/publishing/workspace-context/document-publishing.workspace-context.test.ts',
		message: /^Persisted and published data does not have the same unique$/,
	},
	{
		file: 'src/packages/documents/documents/workspace/context/document-workspace-loading-flow.context.test.ts',
		message: /Cannot read properties of undefined \(reading 'byUnique'\)/,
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
			{ find: /^\/__web-dev-server__web-socket\.js$/, replacement: fromRoot('./utils/vitest/wtr-socket-stub.ts') },
		],
	},
	define: {
		__UMB_TEST_RUN_A11Y__: JSON.stringify(process.env.UMB_TEST_A11Y !== 'off'),
	},
	test: {
		globals: true,
		// More pages than this stall module loads from the Vite server, so waits time out and test frames fail to connect.
		maxWorkers: Math.max(1, Math.min(4, availableParallelism() - 1)),
		// 0 keeps whole values in titles built by `it.each`, which otherwise cuts them at 40 characters.
		taskTitleValueFormatTruncate: 0,
		projects: [
			{
				extends: true,
				test: {
					name: 'unit',
					include: ['src/**/*.test.ts', 'mocks/**/*.test.ts'],
					exclude: [...configDefaults.exclude, ...interactionTestFiles],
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
			const file = error.VITEST_TEST_PATH
				? relative(fromRoot('.'), error.VITEST_TEST_PATH).replaceAll('\\', '/')
				: undefined;
			const known = knownUnhandledErrors.some(
				(entry) => entry.message.test(error.message) && (!entry.file || entry.file === file),
			);
			return known ? false : undefined;
		},
	},
});
