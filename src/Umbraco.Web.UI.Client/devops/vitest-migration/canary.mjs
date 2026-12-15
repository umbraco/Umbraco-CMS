// Gate 2: tests that assert wrong things must fail in Vitest; controls must pass. WTR runs the same files as the reference.
// Expected test names are read from the canary sources, so a runner cannot pass by not reporting a test.
import { readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { OUT_DIR, fileFailed, runVitest, runWtr } from './lib.mjs';

const DIR = 'devops/vitest-migration/canaries';
// In these files the failure surfaces after the test body returned, so it may be charged to the file rather than the test.
const FILE_LEVEL = new Set(['done-twice', 'async-throw', 'unhandled-rejection', 'never-settles']);

const canaryFiles = readdirSync(DIR)
	.filter((file) => file.endsWith('.canary.test.ts'))
	.map((file) => join(DIR, file));
const expected = canaryFiles.map((file) => ({
	file,
	fileLevel: FILE_LEVEL.has(file.split('/').pop().replace('.canary.test.ts', '')),
	names: [...readFileSync(file, 'utf8').matchAll(/\bit(?:\.skip)?\(\s*'([^']+)'/g)].map((match) => match[1]),
}));

const results = {
	wtr: runWtr(canaryFiles, 'canary'),
	vitest: runVitest(undefined, 'canary', `${DIR}/../vitest.canary.config.ts`),
};

function judge(result, { file, fileLevel, names }) {
	const entry = result.files.get(file);
	if (!entry) return names.map((name) => ({ name, ok: false, got: 'file not reported' }));
	const reported = new Map(
		[...entry.tests].map(([key, test]) => [
			key
				.split(' > ')
				.pop()
				.replace(/ #\d+$/, ''),
			test,
		]),
	);
	const rows = names.map((name) => {
		const test = reported.get(name);
		if (!test) return { name, ok: false, got: 'not reported' };
		if (name.startsWith('CONTROL')) return { name, ok: fileLevel || test.state === 'passed', got: test.state };
		if (name.startsWith('SKIPPED')) return { name, ok: test.state === 'skipped', got: test.state };
		if (fileLevel)
			return {
				name,
				ok: fileFailed(entry),
				got: test.state === 'failed' ? 'test failed' : fileFailed(entry) ? 'file failed' : 'passed',
			};
		return { name, ok: test.state === 'failed' && !!test.error, got: test.state, error: test.error?.slice(0, 100) };
	});
	for (const name of reported.keys())
		if (!names.includes(name)) rows.push({ name, ok: false, got: 'reported but not in source' });
	return rows;
}

let vitestMisses = 0;
const report = [];
for (const spec of expected) {
	const wtrRows = judge(results.wtr, spec);
	const vitestRows = judge(results.vitest, spec);
	vitestRows.forEach((row, index) => {
		const wtrRow = wtrRows.find((candidate) => candidate.name === row.name) ?? wtrRows[index];
		if (!row.ok) vitestMisses++;
		report.push({
			file: spec.file.split('/').pop(),
			name: row.name,
			wtr: wtrRow?.got,
			wtrOk: wtrRow?.ok,
			vitest: row.got,
			vitestOk: row.ok,
			error: row.error,
		});
	});
}

for (const row of report) {
	const flag = !row.vitestOk ? 'VITEST MISSES' : !row.wtrOk ? 'wtr misses' : 'ok';
	console.log(`${flag.padEnd(14)} ${row.file.padEnd(34)} ${row.name.padEnd(52)} wtr=${row.wtr} vitest=${row.vitest}`);
}
writeFileSync(join(OUT_DIR, 'canary-report.json'), JSON.stringify(report, null, 2));
console.log(
	vitestMisses === 0 ? `CANARIES OK: ${report.length} expectations` : `CANARIES FAILED: Vitest missed ${vitestMisses}`,
);
process.exit(vitestMisses === 0 ? 0 : 1);
