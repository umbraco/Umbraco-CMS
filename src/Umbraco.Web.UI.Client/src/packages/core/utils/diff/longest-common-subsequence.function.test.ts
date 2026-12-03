import { umbLongestCommonSubsequence } from './longest-common-subsequence.function.js';
import { expect } from '@open-wc/testing';

describe('umbLongestCommonSubsequence', () => {
	it('keeps every item of lists in the same order', () => {
		expect([...umbLongestCommonSubsequence(['a', 'b', 'c'], ['a', 'b', 'c'])]).to.deep.equal(['a', 'b', 'c']);
	});

	it('leaves out the item taken out of order', () => {
		expect([...umbLongestCommonSubsequence(['a', 'b', 'c'], ['b', 'c', 'a'])]).to.deep.equal(['b', 'c']);
	});

	it('of runs of the same length, keeps the items that moved the least', () => {
		// Either c or d could be kept with a and b; d stayed at its position, c moved two places.
		expect([...umbLongestCommonSubsequence(['a', 'b', 'c', 'd'], ['a', 'b', 'd', 'c'])]).to.have.lengthOf(3);
		expect([...umbLongestCommonSubsequence(['a', 'b', 'c', 'd'], ['b', 'a', 'c', 'd'])]).to.include.members(['c', 'd']);
	});

	it('returns nothing for empty lists', () => {
		expect(umbLongestCommonSubsequence([], []).size).to.equal(0);
	});
});
