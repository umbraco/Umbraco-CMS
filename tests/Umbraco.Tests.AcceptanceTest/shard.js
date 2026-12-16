// Runs one shard of the tests, with the spec files spread over the shards.
// Playwright's own --shard gives each shard about the same number of tests, but as a consecutive run of files, so
// areas with slow tests end up together in one shard. This spreads the files, largest first, so slow and fast areas
// mix and the shards take more similar times. Each shard still gets about the same number of tests.
//
// Usage: node shard.js <shard>/<total> <path filter> [Playwright options]
// The path filter is a regular expression, matched against spec file paths the way Playwright matches its own. Only
// one path filter is supported: a second one would select its files in every shard.
// Example: node shard.js 1/2 DefaultConfig --grep "@smoke"
const {spawnSync} = require('child_process');
const path = require('path');
const {pathToFileURL} = require('url');

const usage = 'Usage: node shard.js <shard>/<total> <path filter> [Playwright options]';
const [shardArg, pathFilter, ...options] = process.argv.slice(2);
const [shard, total] = (/^(\d+)\/(\d+)$/.exec(shardArg ?? '') ?? []).slice(1).map(Number);
if (!shard || shard > total || !pathFilter) {
  console.error(usage);
  process.exit(1);
}

if (options.length > 0 && !options[0].startsWith('-')) {
  console.error(`Only one path filter is supported, but "${options[0]}" follows "${pathFilter}".\n${usage}`);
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

// Like Playwright, match the filter against the absolute path and, for paths with backslashes, its file URL.
const filterRegExp = new RegExp(pathFilter, 'i');
const matchesFilter = (absolutePath) => filterRegExp.test(absolutePath) || filterRegExp.test(pathToFileURL(absolutePath).href);

// A spec file can get its tests from a shared module, so the tests count towards the spec file that registers them.
// Files outside the path filter are listed only because a project depends on them, and run in every shard anyway.
const testCountByFile = new Map(
  report.suites
    .map(fileSuite => [path.resolve(report.config.rootDir, fileSuite.file), countTests(fileSuite)])
    .filter(([absolutePath, tests]) => tests > 0 && matchesFilter(absolutePath))
    .map(([absolutePath, tests]) => [path.relative(process.cwd(), absolutePath).split(path.sep).join('/'), tests]),
);
if (testCountByFile.size === 0) {
  console.error(`No tests found in files matching "${pathFilter}".`);
  process.exit(1);
}
if (testCountByFile.size < total) {
  console.error(`Only ${testCountByFile.size} files match "${pathFilter}", so ${total} shards would leave some without tests.`);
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

const escapeRegExp = (text) => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const run = runPlaywright([...files.map(escapeRegExp), ...options], {stdio: 'inherit'});
process.exit(run.status ?? 1);
