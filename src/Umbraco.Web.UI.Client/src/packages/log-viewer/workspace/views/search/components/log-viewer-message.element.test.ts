import { UmbLogViewerMessageElement } from './log-viewer-message.element.js';
import { expect, fixture, html } from '@open-wc/testing';

function findTextNode(root: Node, text: string): Text {
	const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
	while (walker.nextNode()) {
		const node = walker.currentNode as Text;
		if (node.data.trim() === text) return node;
	}
	throw new Error(`Text "${text}" not found`);
}

function rectOf(node: Text, start: number, end: number): DOMRect {
	const range = document.createRange();
	range.setStart(node, start);
	range.setEnd(node, end);
	return range.getBoundingClientRect();
}

function expectFirstCharacterBeforeTheRest(root: Node, text: string) {
	const node = findTextNode(root, text);
	const offset = node.data.indexOf(text);
	const first = rectOf(node, offset, offset + 1);
	const rest = rectOf(node, offset + 1, offset + text.length);
	expect(first.right, `"${text[0]}" sits to the left of "${text.slice(1)}"`).to.be.at.most(rest.left + 1);
}

function expectColonAfterName(root: ParentNode, name: string) {
	const cell = [...root.querySelectorAll('.property-name')].find((el) => el.textContent?.includes(name))!;
	const nameNode = findTextNode(cell, name);
	const nameRect = rectOf(nameNode, 0, nameNode.length);
	const colonRect = rectOf(findTextNode(cell, ':'), 0, 1);
	expect(colonRect.left, `":" follows "${name}"`).to.be.at.least(nameRect.right - 1);
}

describe('UmbLogViewerMessageElement', () => {
	it('is defined with its own instance', () => {
		expect(document.createElement('umb-log-viewer-message')).to.be.instanceOf(UmbLogViewerMessageElement);
	});

	for (const dir of ['ltr', 'rtl']) {
		it(`keeps log messages, property names and values in their own direction in ${dir}`, async () => {
			const container = await fixture<HTMLDivElement>(html`
				<div dir=${dir} style="width: 1000px">
					<umb-log-viewer-message
						open
						.renderedMessage=${'"Home" was published'}
						.properties=${[{ name: '@RequestPath', value: '/umbraco/api' }]}></umb-log-viewer-message>
				</div>
			`);
			const element = container.querySelector<UmbLogViewerMessageElement>('umb-log-viewer-message')!;
			await element.updateComplete;
			const root = element.shadowRoot!;

			expectFirstCharacterBeforeTheRest(root, '"Home" was published');
			expectFirstCharacterBeforeTheRest(root, '@MessageTemplate');
			expectFirstCharacterBeforeTheRest(root, '@RequestPath');
			expectFirstCharacterBeforeTheRest(root, '/umbraco/api');
			expectColonAfterName(root, '@RequestPath');
		});
	}
});
