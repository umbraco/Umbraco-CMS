/**
 * How alike two texts are, from 0 to 1, by the words they share, counted with repetition and in any order.
 * @param {string} a - The first text.
 * @param {string} b - The second text.
 * @returns {number} 1 for the same words, 0 for none in common.
 */
export function umbTextSimilarity(a: string, b: string): number {
	const wordsA = countWords(a);
	const wordsB = countWords(b);
	let shared = 0;
	let total = 0;
	for (const [word, count] of wordsA) {
		shared += Math.min(count, wordsB.get(word) ?? 0);
		total += count;
	}
	for (const count of wordsB.values()) total += count;
	return total === 0 ? 1 : (2 * shared) / total;
}

/**
 * How many times each word occurs in a text, ignoring case.
 * @param {string} text - The text.
 * @returns {Map<string, number>} The count of each word.
 */
function countWords(text: string): Map<string, number> {
	const words = new Map<string, number>();
	for (const word of text.toLowerCase().match(/[\p{L}\p{N}]+/gu) ?? []) {
		words.set(word, (words.get(word) ?? 0) + 1);
	}
	return words;
}
