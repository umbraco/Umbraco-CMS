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
	range.setStart(offsetNode, isAtOppositeEnd(caret, x) ? offsetNode.textContent!.length - offset : offset);
	return range;
}

/**
 * Tells whether the browser returned the wrong end of a text node.
 * Chromium swaps the start and the end of right-to-left text that sits in a left-to-right line (#24023).
 * @param {CaretPosition} caret The caret position that the browser returned.
 * @param {number} x The horizontal viewport coordinate that was asked for.
 * @returns {boolean} True when the point is over the character at the other end of the text.
 */
function isAtOppositeEnd({ offsetNode, offset }: CaretPosition, x: number): boolean {
	if (!(offsetNode instanceof Text)) return false;

	const { length } = offsetNode;
	if (length < 2) return false;
	if (offset > 0 && offset < length) return false;

	const oppositeCharacter = offset === 0 ? length - 1 : 0;
	const range = document.createRange();
	range.setStart(offsetNode, oppositeCharacter);
	range.setEnd(offsetNode, oppositeCharacter + 1);
	const { left, right } = range.getBoundingClientRect();
	return left <= x && x <= right;
}
