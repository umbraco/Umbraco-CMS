/** A run of items in the same order in both lists: how many items it keeps, and how far they moved in total. */
interface UmbCommonRun {
	length: number;
	cost: number;
}

const EMPTY_RUN: UmbCommonRun = Object.freeze({ length: 0, cost: 0 });

/**
 * The longest run of items in the same order in both lists. Of runs of the same length, the one whose items moved
 * the least is taken, so that the items reported as moved are the ones an editor moved.
 *
 * Each item must occur at most once in each list, as the run is returned as a set of items.
 * @param {Array<string>} a - The first list.
 * @param {Array<string>} b - The second list.
 * @returns {Set<string>} The items of the run.
 */
export function umbLongestCommonSubsequence(a: Array<string>, b: Array<string>): Set<string> {
	const runs = buildRuns(a, b);
	const kept = new Set<string>();
	for (let i = 0, j = 0; i < a.length && j < b.length; ) {
		const here = runs[i][j];
		if (a[i] === b[j] && isSameRun(here, keptRun(runs, i, j))) {
			kept.add(a[i]);
			i++;
			j++;
		} else if (isSameRun(here, runs[i + 1][j])) {
			i++;
		} else {
			j++;
		}
	}
	return kept;
}

/**
 * The best run for the lists from a[i] and b[j] on, for every i and j.
 * @param {Array<string>} a - The first list.
 * @param {Array<string>} b - The second list.
 * @returns {Array<Array<UmbCommonRun>>} The runs, by i and j.
 */
function buildRuns(a: Array<string>, b: Array<string>): Array<Array<UmbCommonRun>> {
	const runs = Array.from({ length: a.length + 1 }, () => new Array<UmbCommonRun>(b.length + 1).fill(EMPTY_RUN));
	for (let i = a.length - 1; i >= 0; i--) {
		for (let j = b.length - 1; j >= 0; j--) {
			runs[i][j] = bestRunAt(a, b, runs, i, j);
		}
	}
	return runs;
}

/**
 * The best run from a[i] and b[j] on: skip a[i], skip b[j], or keep the item when both lists have it here.
 * @param {Array<string>} a - The first list.
 * @param {Array<string>} b - The second list.
 * @param {Array<Array<UmbCommonRun>>} runs - The runs found so far, for every later i and j.
 * @param {number} i - The index in the first list.
 * @param {number} j - The index in the second list.
 * @returns {UmbCommonRun} The run.
 */
function bestRunAt(
	a: Array<string>,
	b: Array<string>,
	runs: Array<Array<UmbCommonRun>>,
	i: number,
	j: number,
): UmbCommonRun {
	const skipped = isBetterRun(runs[i + 1][j], runs[i][j + 1]) ? runs[i + 1][j] : runs[i][j + 1];
	if (a[i] !== b[j]) return skipped;
	const kept = keptRun(runs, i, j);
	return isBetterRun(kept, skipped) ? kept : skipped;
}

/**
 * The run that keeps the item at a[i] and b[j].
 * @param {Array<Array<UmbCommonRun>>} runs - The runs, for every later i and j.
 * @param {number} i - The index in the first list.
 * @param {number} j - The index in the second list.
 * @returns {UmbCommonRun} The run.
 */
function keptRun(runs: Array<Array<UmbCommonRun>>, i: number, j: number): UmbCommonRun {
	const rest = runs[i + 1][j + 1];
	return { length: rest.length + 1, cost: rest.cost + Math.abs(i - j) };
}

/**
 * Whether a run is at least as good as another: longer, or as long and moving its items no further.
 * @param {UmbCommonRun} run - The run.
 * @param {UmbCommonRun} other - The other run.
 * @returns {boolean} True if the run is at least as good.
 */
function isBetterRun(run: UmbCommonRun, other: UmbCommonRun): boolean {
	return run.length > other.length || (run.length === other.length && run.cost <= other.cost);
}

/**
 * Whether two runs are as long and move their items as far.
 * @param {UmbCommonRun} run - The run.
 * @param {UmbCommonRun} other - The other run.
 * @returns {boolean} True if the runs are alike.
 */
function isSameRun(run: UmbCommonRun, other: UmbCommonRun): boolean {
	return run.length === other.length && run.cost === other.cost;
}
