const BLOCK_ELEMENTS = new Set([
	'address',
	'article',
	'aside',
	'blockquote',
	'br',
	'dd',
	'div',
	'dl',
	'dt',
	'figcaption',
	'figure',
	'footer',
	'h1',
	'h2',
	'h3',
	'h4',
	'h5',
	'h6',
	'header',
	'hr',
	'li',
	'ol',
	'p',
	'pre',
	'section',
	'table',
	'td',
	'th',
	'tr',
	'ul',
]);

const ZERO_WIDTH_SPACE = new RegExp(String.fromCharCode(0x200b), 'g');

/**
 * The text of a piece of HTML as a reader sees it: one line per paragraph, list item or other block, with
 * whitespace collapsed within a line.
 * @param {string} html - The HTML.
 * @returns {string} The text.
 */
export function umbHtmlToText(html: string): string {
	if (!html) return '';
	const doc = new DOMParser().parseFromString(html, 'text/html');
	const lines: Array<string> = [];
	let line = '';
	const flush = () => {
		const text = line.replace(ZERO_WIDTH_SPACE, '').replace(/\s+/g, ' ').trim();
		if (text) lines.push(text);
		line = '';
	};
	const walk = (node: Node) => {
		if (node.nodeType === Node.TEXT_NODE) {
			line += node.textContent ?? '';
			return;
		}
		if (node.nodeType !== Node.ELEMENT_NODE) return;
		const name = (node as Element).localName;
		if (name === 'script' || name === 'style') return;
		const isBlock = BLOCK_ELEMENTS.has(name);
		if (isBlock) flush();
		node.childNodes.forEach(walk);
		if (isBlock) flush();
	};
	walk(doc.body);
	flush();
	return lines.join('\n');
}
