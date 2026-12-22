/**
 * Finds the text position under a point inside a shadow root.
 * @param {ShadowRoot} shadowRoot The shadow root to look inside.
 * @param {number} x The horizontal viewport coordinate.
 * @param {number} y The vertical viewport coordinate.
 * @returns {Range | null} A collapsed range at the text position, or null when there is none.
 */
export function shadowCaretRangeFromPoint(shadowRoot: ShadowRoot, x: number, y: number): Range | null {
	const caret = document.caretPositionFromPoint(x, y, { shadowRoots: [shadowRoot] });
	if (!caret) return null;

	const { offsetNode, offset } = caret;
	const range = document.createRange();
	range.setStart(offsetNode, offset);

	// Chromium swaps the start and the end of right-to-left text that sits in a left-to-right line (#24023).
	const length = offsetNode.nodeType === Node.TEXT_NODE ? offsetNode.textContent!.length : 0;
	if (length > 1 && (offset === 0 || offset === length)) {
		const oppositeCharacter = offset === 0 ? length - 1 : 0;
		range.setStart(offsetNode, oppositeCharacter);
		range.setEnd(offsetNode, oppositeCharacter + 1);
		const { left, right } = range.getBoundingClientRect();
		const isSwapped = left <= x && x <= right;
		range.setStart(offsetNode, isSwapped ? length - offset : offset);
		range.collapse(true);
	}

	return range;
}
