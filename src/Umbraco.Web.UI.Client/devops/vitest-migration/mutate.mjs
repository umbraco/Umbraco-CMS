// Gate 3: plant each defect, check both runners fail on the same tests, revert, check both pass again.
// node devops/vitest-migration/mutate.mjs [mutation ids...]
import { existsSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { OUT_DIR, failedTests, fileFailed, runVitest, runWtr } from './lib.mjs';
import { mutations } from './mutations.mjs';

const RECOVERY = join(OUT_DIR, 'mutation-in-progress.json');
const restore = (reason) => {
	if (!existsSync(RECOVERY)) return;
	const { file, original } = JSON.parse(readFileSync(RECOVERY, 'utf8'));
	writeFileSync(file, original);
	rmSync(RECOVERY);
	if (reason) console.log(`restored ${file} ${reason}`);
};
restore('from an interrupted run');
for (const signal of ['SIGINT', 'SIGTERM']) process.on(signal, () => (restore(), process.exit(130)));

const failures = (result, files) =>
	files.flatMap((file) => {
		const entry = result.files.get(file);
		if (!entry) return [`${file} :: not reported`];
		return [
			...failedTests(entry).map((key) => `${file} :: ${key}`),
			...(entry.errors.length ? [`${file} :: <file errors>`] : []),
		];
	});
const green = (result, files) =>
	files.every((file) => result.files.get(file)?.tests.size > 0 && !fileFailed(result.files.get(file)));
const sameSet = (a, b) => a.length === b.length && a.every((item) => b.includes(item));

const ids = process.argv.slice(2);
const report = [];
for (const mutation of ids.length ? mutations.filter((candidate) => ids.includes(candidate.id)) : mutations) {
	const original = readFileSync(mutation.file, 'utf8');
	const occurrences = original.split(mutation.find).length - 1;
	if (occurrences !== 1) {
		report.push({ id: mutation.id, verdict: `ANCHOR FOUND ${occurrences} TIMES` });
		continue;
	}
	writeFileSync(RECOVERY, JSON.stringify({ file: mutation.file, original }));
	writeFileSync(mutation.file, original.replace(mutation.find, mutation.replace));
	let mutant;
	try {
		mutant = {
			vitest: runVitest(mutation.tests, `mutant-${mutation.id}`),
			wtr: mutation.vitestOnly ? undefined : runWtr(mutation.tests, `mutant-${mutation.id}`),
		};
	} finally {
		restore();
	}
	if (readFileSync(mutation.file, 'utf8') !== original) throw new Error(`${mutation.file} was not restored`);
	const reverted = {
		vitest: runVitest(mutation.tests, `reverted-${mutation.id}`),
		wtr: mutation.vitestOnly ? undefined : runWtr(mutation.tests, `reverted-${mutation.id}`),
	};

	const vitestFailures = failures(mutant.vitest, mutation.tests);
	const wtrFailures = mutant.wtr ? failures(mutant.wtr, mutation.tests) : undefined;
	const missing = (list) => (mutation.mustFail ?? []).filter((name) => !list.some((failure) => failure.includes(name)));
	const revertedGreen =
		green(reverted.vitest, mutation.tests) && (!reverted.wtr || green(reverted.wtr, mutation.tests));

	let verdict;
	if (vitestFailures.length === 0) verdict = 'VITEST MISSED';
	else if (!revertedGreen) verdict = 'NOT GREEN AFTER REVERT';
	else if (missing(vitestFailures).length) verdict = 'WRONG TEST FAILED IN VITEST';
	else if (!wtrFailures) verdict = 'caught by Vitest (Vitest-only file)';
	else if (wtrFailures.length === 0) verdict = 'caught by Vitest only';
	else if (!sameSet(vitestFailures, wtrFailures)) verdict = 'caught by both, different tests';
	else verdict = 'caught by both, same tests';

	const row = { id: mutation.id, why: mutation.why, verdict, vitestFailures, wtrFailures, revertedGreen };
	report.push(row);
	console.log(`${verdict.padEnd(38)} ${mutation.id}`);
	for (const failure of vitestFailures) console.log(`    vitest: ${failure}`);
	for (const failure of wtrFailures ?? []) console.log(`    wtr:    ${failure}`);
}

writeFileSync(join(OUT_DIR, 'mutation-report.json'), JSON.stringify(report, null, 2));
const bad = report.filter((row) => /MISSED|NOT GREEN|WRONG|ANCHOR/.test(row.verdict));
console.log(
	bad.length
		? `MUTATIONS FAILED: ${bad.map((row) => row.id).join(', ')}`
		: `MUTATIONS OK: ${report.length} caught and reverted`,
);
process.exit(bad.length ? 1 : 0);
