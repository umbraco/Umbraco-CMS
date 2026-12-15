import { writeFileSync } from 'node:fs';
import { relative } from 'node:path';
import { defaultReporter } from '@web/test-runner';
import config from '../../web-test-runner.config.mjs';

const toTests = (suite, parents = []) => [
	...suite.tests.map((test) => ({
		path: [...parents, test.name],
		state: test.skipped ? 'skipped' : test.passed ? 'passed' : 'failed',
		error: test.error?.message,
	})),
	...suite.suites.flatMap((child) => toTests(child, [...parents, child.name])),
];

const jsonReporter = {
	onTestRunFinished({ sessions }) {
		const modules = sessions.map((session) => ({
			file: relative(process.cwd(), session.testFile),
			state: session.passed ? 'passed' : 'failed',
			errors: session.errors.map((error) => error.message),
			tests: session.testResults ? toTests(session.testResults) : [],
		}));
		writeFileSync(process.env.HARNESS_OUT, JSON.stringify({ runner: 'wtr', modules, unhandled: [] }));
	},
};

export default { ...config, reporters: [defaultReporter(), jsonReporter] };
