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
	// For the lists from a[i] and b[j] on: the length of the best run, and how far its items moved in total.
	const runLength = Array.from({ length: a.length + 1 }, () => new Array<number>(b.length + 1).fill(0));
	const moveCost = Array.from({ length: a.length + 1 }, () => new Array<number>(b.length + 1).fill(0));
	const isBetterRun = (length: number, cost: number, otherLength: number, otherCost: number) =>
		length > otherLength || (length === otherLength && cost <= otherCost);

	for (let i = a.length - 1; i >= 0; i--) {
		for (let j = b.length - 1; j >= 0; j--) {
			// Skip a[i], or skip b[j], whichever leaves the better run.
			let length = runLength[i + 1][j];
			let cost = moveCost[i + 1][j];
			if (!isBetterRun(length, cost, runLength[i][j + 1], moveCost[i][j + 1])) {
				length = runLength[i][j + 1];
				cost = moveCost[i][j + 1];
			}
			// Or keep the item when both lists have it here.
			if (a[i] === b[j]) {
				const keptLength = runLength[i + 1][j + 1] + 1;
				const keptCost = moveCost[i + 1][j + 1] + Math.abs(i - j);
				if (isBetterRun(keptLength, keptCost, length, cost)) {
					length = keptLength;
					cost = keptCost;
				}
			}
			runLength[i][j] = length;
			moveCost[i][j] = cost;
		}
	}

	const kept = new Set<string>();
	for (let i = 0, j = 0; i < a.length && j < b.length; ) {
		const keptHere =
			a[i] === b[j] &&
			runLength[i][j] === runLength[i + 1][j + 1] + 1 &&
			moveCost[i][j] === moveCost[i + 1][j + 1] + Math.abs(i - j);
		if (keptHere) {
			kept.add(a[i]);
			i++;
			j++;
		} else if (runLength[i][j] === runLength[i + 1][j] && moveCost[i][j] === moveCost[i + 1][j]) {
			i++;
		} else {
			j++;
		}
	}
	return kept;
}
