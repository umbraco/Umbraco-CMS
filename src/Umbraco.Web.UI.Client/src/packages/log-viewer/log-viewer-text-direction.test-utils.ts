import { expect } from '@open-wc/testing';

/**
 * Measures part of a text node.
 * @param {Text} node - The text node.
 * @param {number} start - The first character offset.
 * @param {number} end - The offset after the last character.
 * @returns {DOMRect} The box around those characters.
 */
function rectOf(node: Text, start: number, end: number): DOMRect {
	const range = document.createRange();
	range.setStart(node, start);
	range.setEnd(node, end);
	return range.getBoundingClientRect();
}

/**
 * Yields every text node under `root`, including those in shadow roots.
 * @param {Node} root - The node to walk.
 * @yields {Text} Each text node in tree order.
 */
function* textNodesIn(root: Node): Generator<Text> {
	const walker = document.createTreeWalker(root, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT);
	while (walker.nextNode()) {
		const node = walker.currentNode;
		if (node instanceof Text) yield node;
		else if (node instanceof Element && node.shadowRoot) yield* textNodesIn(node.shadowRoot);
	}
}

/**
 * Finds the rendered text node holding `text`, looking into shadow roots too.
 * @param {Node} root - The node to search from.
 * @param {string} text - The text to find.
 * @returns {Text} The first text node with that text that takes up space on screen.
 */
export function findRenderedTextNode(root: Node, text: string): Text {
	for (const node of textNodesIn(root)) {
		if (node.data.trim() === text && rectOf(node, 0, node.length).width > 0) return node;
	}
	throw new Error(`Rendered text "${text}" not found`);
}

/**
 * Asserts that the first character of `text` is drawn to the left of the rest.
 * @param {Node} root - The node to search from.
 * @param {string} text - The text to check.
 */
export function expectFirstCharacterBeforeTheRest(root: Node, text: string) {
	const node = findRenderedTextNode(root, text);
	const offset = node.data.indexOf(text);
	const first = rectOf(node, offset, offset + 1);
	const rest = rectOf(node, offset + 1, offset + text.length);
	expect(first.right, `"${text[0]}" sits to the left of "${text.slice(1)}"`).to.be.at.most(rest.left + 1);
}

/**
 * Asserts that the last character of `text` is drawn to the right of the rest.
 * @param {Node} root - The node to search from.
 * @param {string} text - The text to check.
 */
export function expectLastCharacterAfterTheRest(root: Node, text: string) {
	const node = findRenderedTextNode(root, text);
	const offset = node.data.indexOf(text);
	const rest = rectOf(node, offset, offset + text.length - 1);
	const last = rectOf(node, offset + text.length - 1, offset + text.length);
	expect(last.left, `"${text.slice(-1)}" sits to the right of "${text.slice(0, -1)}"`).to.be.at.least(rest.right - 1);
}

/**
 * Asserts that a colon is drawn to the right of `name` within the same container.
 * @param {Node} container - The element holding the name and its colon.
 * @param {string} name - The name the colon should follow.
 */
export function expectColonAfterName(container: Node, name: string) {
	const nameNode = findRenderedTextNode(container, name);
	const nameRect = rectOf(nameNode, 0, nameNode.length);
	const colonRect = rectOf(findRenderedTextNode(container, ':'), 0, 1);
	expect(colonRect.left, `":" follows "${name}"`).to.be.at.least(nameRect.right - 1);
}
