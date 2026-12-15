// Gate 1: Vitest must report every test WTR reports, with the same state, and both must be fully green.
// node devops/vitest-migration/parity.mjs [--wtr=golden|run] [test files...]
import { writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { OUT_DIR, compare, only, readGolden, runVitest, runWtr, totals } from './lib.mjs';

const args = process.argv.slice(2);
const wtrMode = args.find((arg) => arg.startsWith('--wtr='))?.slice(6) ?? 'golden';
const files = args.filter((arg) => !arg.startsWith('--'));

const wtr = wtrMode === 'run' ? runWtr(files, 'parity') : only(readGolden(), files);
const vitest = runVitest(files, 'parity');
const diffs = compare(wtr, vitest);
const sides = { wtr: totals(wtr), vitest: totals(vitest) };

console.log(`WTR (${wtrMode})`, JSON.stringify(sides.wtr));
console.log(`Vitest (${vitest.seconds}s, exit ${vitest.exitCode})`, JSON.stringify(sides.vitest));
for (const diff of diffs) console.log('DIFF', JSON.stringify(diff));
writeFileSync(
	join(OUT_DIR, 'parity-report.json'),
	JSON.stringify({ wtrMode, files, sides, diffs, vitestSeconds: vitest.seconds }, null, 2),
);

const green = (side) => side.failed === 0 && side.failedFiles === 0;
const ok = diffs.length === 0 && green(sides.wtr) && green(sides.vitest) && vitest.exitCode === 0;
console.log(ok ? 'PARITY OK' : `PARITY FAILED: ${diffs.length} differences`);
process.exit(ok ? 0 : 1);
