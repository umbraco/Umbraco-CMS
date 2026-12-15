import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, rmSync } from 'node:fs';
import { join, resolve } from 'node:path';

export const OUT_DIR = resolve('node_modules/.cache/vitest-migration');
export const GOLDEN = join(OUT_DIR, 'wtr-golden.json');
mkdirSync(OUT_DIR, { recursive: true });

/** Normalises either runner's harness JSON to files → tests, with unhandled errors charged to their file. */
export function normalise(raw) {
	const files = new Map();
	const fileEntry = (file) => {
		if (!files.has(file)) files.set(file, { state: 'passed', errors: [], tests: new Map() });
		return files.get(file);
	};
	for (const module of raw.modules) {
		const entry = fileEntry(module.file);
		entry.state = module.state;
		entry.errors.push(...module.errors);
		for (const test of module.tests) {
			let key = test.path.join(' > ');
			for (let n = 2; entry.tests.has(key); n++) key = `${test.path.join(' > ')} #${n}`;
			entry.tests.set(key, {
				state: test.state === 'passed' || test.state === 'failed' ? test.state : 'skipped',
				error: test.error,
			});
		}
	}
	for (const error of raw.unhandled)
		fileEntry(error.file ?? '<unattributed>').errors.push(`unhandled: ${error.message}`);
	return { runner: raw.runner, files };
}

export const failedTests = (entry) =>
	[...entry.tests].filter(([, test]) => test.state === 'failed').map(([key]) => key);
export const fileFailed = (entry) =>
	entry.state === 'failed' || entry.errors.length > 0 || failedTests(entry).length > 0;

export function only(result, files) {
	if (!files?.length) return result;
	return { ...result, files: new Map([...result.files].filter(([file]) => files.includes(file))) };
}

function run(command, args, out) {
	// A runner that dies before reporting must not leave an earlier run's results to be read.
	rmSync(out, { force: true });
	const started = Date.now();
	const child = spawnSync('npx', [command, ...args], {
		env: { ...process.env, HARNESS_OUT: out },
		encoding: 'utf8',
		maxBuffer: 1 << 28,
	});
	const seconds = (Date.now() - started) / 1000;
	const log = `${child.stdout}\n${child.stderr}`;
	if (!existsSync(out)) throw new Error(`${command} wrote no results (exit ${child.status}).\n${log.slice(-3000)}`);
	return { ...normalise(JSON.parse(readFileSync(out, 'utf8'))), exitCode: child.status, seconds, log };
}

export const runWtr = (files, name) =>
	run(
		'web-test-runner',
		['--config', 'devops/vitest-migration/wtr.harness.config.mjs', ...(files?.length ? ['--files', ...files] : [])],
		join(OUT_DIR, `${name}.wtr.json`),
	);

export const runVitest = (files, name, config) =>
	run(
		'vitest',
		[
			'run',
			'--reporter=dot',
			'--reporter=./devops/vitest-migration/vitest-json-reporter.mjs',
			...(config ? ['--config', config] : []),
			...(files ?? []),
		],
		join(OUT_DIR, `${name}.vitest.json`),
	);

export const readGolden = () => {
	if (!existsSync(GOLDEN)) throw new Error(`No WTR golden at ${GOLDEN}; record it from untouched tests first.`);
	return { ...normalise(JSON.parse(readFileSync(GOLDEN, 'utf8'))), exitCode: 0, seconds: 0 };
};

/** Every difference between two runs: files or tests only one side reported, states that differ, errors on one side only. */
export function compare(left, right) {
	const diffs = [];
	for (const file of new Set([...left.files.keys(), ...right.files.keys()])) {
		const a = left.files.get(file);
		const b = right.files.get(file);
		if (!a || !b) {
			// A file without tests or errors on the side that ran it loses nothing by being left out of the other.
			const present = a ?? b;
			if (present.tests.size === 0 && present.errors.length === 0) continue;
			diffs.push({ file, kind: `only reported by ${a ? left.runner : right.runner}` });
			continue;
		}
		// Tests restored since the reference run have nothing to compare against; the parity gate still needs them green.
		if (a.tests.size === 0 && a.errors.length === 0) continue;
		if (a.errors.length > 0 !== b.errors.length > 0) {
			diffs.push({
				file,
				kind: 'file errors on one side',
				[left.runner]: a.errors.slice(0, 3),
				[right.runner]: b.errors.slice(0, 3),
			});
		}
		for (const key of new Set([...a.tests.keys(), ...b.tests.keys()])) {
			const ta = a.tests.get(key);
			const tb = b.tests.get(key);
			if (!ta || !tb) diffs.push({ file, test: key, kind: `test only reported by ${ta ? left.runner : right.runner}` });
			else if (ta.state !== tb.state)
				diffs.push({
					file,
					test: key,
					kind: 'state differs',
					[left.runner]: ta.state,
					[right.runner]: tb.state,
					error: ta.error ?? tb.error,
				});
		}
	}
	return diffs;
}

export function totals(result) {
	const t = { files: result.files.size, passed: 0, failed: 0, skipped: 0, filesWithErrors: 0, failedFiles: 0 };
	for (const entry of result.files.values()) {
		for (const test of entry.tests.values()) t[test.state]++;
		if (entry.errors.length) t.filesWithErrors++;
		if (fileFailed(entry)) t.failedFiles++;
	}
	return t;
}
