// Runs one shard of the tests, with the spec files spread over the shards so each gets the same number of tests.
// Playwright's own --shard cuts the ordered list of files into consecutive parts, which run for very different times.
//
// Usage: node shard.js <shard>/<total> <path filter> [Playwright options]
// Example: node shard.js 1/2 DefaultConfig --grep "@smoke"
const {spawnSync} = require('child_process');
const path = require('path');

const [shardArg, pathFilter, ...options] = process.argv.slice(2);
const [shard, total] = (/^(\d+)\/(\d+)$/.exec(shardArg ?? '') ?? []).slice(1).map(Number);
if (!shard || shard > total || !pathFilter) {
  console.error('Usage: node shard.js <shard>/<total> <path filter> [Playwright options]');
  process.exit(1);
}

// These options pick a subset of the tests themselves, and would apply to both the list and the run of the shard.
const conflictingOption = options.find(option => /^--(shard|last-failed|only-changed)(=|$)/.test(option));
if (conflictingOption) {
  console.error(`${conflictingOption} cannot be combined with shard.js, as tests would be left out.`);
  process.exit(1);
}

const playwrightCli = require.resolve('@playwright/test/cli');
const runPlaywright = (args, spawnOptions) => spawnSync(process.execPath, [playwrightCli, 'test', ...args], spawnOptions);

const listing = runPlaywright([pathFilter, ...options, '--list', '--reporter=json'], {
  encoding: 'utf8',
  maxBuffer: 256 * 1024 * 1024,
  stdio: ['ignore', 'pipe', 'inherit'],
});
if (listing.status !== 0) {
  console.error('Could not list the tests to split into shards.');
  process.exit(listing.status ?? 1);
}

let report;
try {
  report = JSON.parse(listing.stdout);
} catch {
  console.error('Could not read the list of tests, as Playwright printed something other than the JSON report:');
  console.error(listing.stdout.slice(0, 2000));
  process.exit(1);
}
const countTests = (suite) =>
  (suite.specs ?? []).reduce((count, spec) => count + spec.tests.length, 0) +
  (suite.suites ?? []).reduce((count, child) => count + countTests(child), 0);

// A spec file can get its tests from a shared module, so the tests count towards the spec file that registers them.
// Files outside the path filter are listed only because a project depends on them, and run in every shard anyway.
const testCountByFile = new Map(
  report.suites
    .map(fileSuite => [path.relative(process.cwd(), path.resolve(report.config.rootDir, fileSuite.file)).split(path.sep).join('/'), countTests(fileSuite)])
    .filter(([file, tests]) => tests > 0 && new RegExp(pathFilter, 'i').test(file)),
);
if (testCountByFile.size === 0) {
  console.error(`No tests found in files matching "${pathFilter}".`);
  process.exit(1);
}

// Largest files first, each to the shard with the fewest tests so far. Every shard computes the same split.
const shards = Array.from({length: total}, () => ({files: [], tests: 0}));
const filesBySize = [...testCountByFile].sort(([fileA, testsA], [fileB, testsB]) => testsB - testsA || (fileA < fileB ? -1 : 1));
for (const [file, tests] of filesBySize) {
  const smallest = shards.reduce((least, candidate) => (candidate.tests < least.tests ? candidate : least));
  smallest.files.push(file);
  smallest.tests += tests;
}

const {files, tests} = shards[shard - 1];
console.log(`Shard ${shard}/${total}: ${tests} tests in ${files.length} files`);
if (files.length === 0) {
  process.exit(0);
}

const escapeRegExp = (text) => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const run = runPlaywright([...files.map(escapeRegExp), ...options], {stdio: 'inherit'});
process.exit(run.status ?? 1);
