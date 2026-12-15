import { writeFileSync } from 'node:fs';
import { relative } from 'node:path';

// Per-test results plus module and unhandled errors, which Vitest reports apart from the test's own state.
export default class HarnessVitestReporter {
	onTestRunEnd(testModules, unhandledErrors, reason) {
		const modules = testModules.map((module) => ({
			file: relative(process.cwd(), module.moduleId),
			state: module.state(),
			errors: [
				...module.errors().map((error) => error.message),
				...Array.from(module.children.allSuites())
					.filter((suite) => suite.state() === 'failed')
					.flatMap((suite) => suite.errors().map((error) => `suite "${suite.fullName}": ${error.message}`)),
			],
			tests: Array.from(module.children.allTests(), (test) => {
				const path = [test.name];
				for (let parent = test.parent; parent && parent.type !== 'module'; parent = parent.parent)
					path.unshift(parent.name);
				const result = test.result();
				return { path, state: result.state, error: result.errors?.[0]?.message };
			}),
		}));
		const unhandled = unhandledErrors.map((error) => ({
			file: error.VITEST_TEST_PATH ? relative(process.cwd(), error.VITEST_TEST_PATH) : undefined,
			test: error.VITEST_TEST_NAME,
			message: error.message,
		}));
		writeFileSync(process.env.HARNESS_OUT, JSON.stringify({ runner: 'vitest', reason, modules, unhandled }));
	}
}
