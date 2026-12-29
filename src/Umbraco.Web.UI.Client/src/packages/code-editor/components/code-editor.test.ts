import { UmbCodeEditorElement } from './code-editor.element.js';
import { expect } from 'vitest';
import { aTimeout, fixture, html, oneEvent } from '@open-wc/testing-helpers';

/**
 * Lists the visible characters of a rendered line with their column and their box on the screen.
 * Spaces are left out: the caret beside a space between two text directions can belong to either side.
 * @param {HTMLElement} viewLine The rendered line.
 * @yields {{ character: string, column: number, box: DOMRect }} Each visible character.
 */
function* visibleCharacters(viewLine: HTMLElement) {
	const textNodes = document.createTreeWalker(viewLine, NodeFilter.SHOW_TEXT);
	const range = document.createRange();
	let column = 1;
	while (textNodes.nextNode()) {
		const text = textNodes.currentNode as Text;
		for (let i = 0; i < text.length; i++, column++) {
			range.setStart(text, i);
			range.setEnd(text, i + 1);
			const character = text.data[i];
			if (character.trim()) yield { character, column, box: range.getBoundingClientRect() };
		}
	}
}

describe('UmbCodeEditorElement', () => {
	it('lays out the editor left to right in a right-to-left document', async () => {
		const container = await fixture<HTMLDivElement>(html`<div dir="rtl"><umb-code-editor></umb-code-editor></div>`);
		const element = container.querySelector<UmbCodeEditorElement>('umb-code-editor')!;
		await element.updateComplete;

		expect(getComputedStyle(element.shadowRoot!.querySelector('#editor-container')!).direction).to.equal('ltr');
	});

	it('finds the character under the pointer in left-to-right, right-to-left and mixed text', async () => {
		const lines = ['Hello world', 'مرحبا بكم', 'مرحبا world'];
		const element = await fixture<UmbCodeEditorElement>(
			html`<umb-code-editor style="width: 600px; --editor-height: 200px" .code=${lines.join('\n')}></umb-code-editor>`,
		);
		if (!element.editor) await oneEvent(element, 'loaded');
		const monacoEditor = element.editor!.monacoEditor!;
		await element.updateComplete;
		monacoEditor.render(true);

		const viewLines = [...element.shadowRoot!.querySelectorAll<HTMLElement>('.view-line')].sort(
			(a, b) => a.offsetTop - b.offsetTop,
		);
		expect(viewLines.length).to.equal(lines.length);

		viewLines.forEach((viewLine, lineIndex) => {
			for (const { character, column, box } of visibleCharacters(viewLine)) {
				for (const x of [box.left + box.width / 4, box.left + (box.width * 3) / 4]) {
					const position = monacoEditor.getTargetAtClientPoint(x, box.top + box.height / 2)?.position;
					expect(position?.lineNumber).to.equal(lineIndex + 1);
					expect(position?.column, `"${character}" in "${lines[lineIndex]}"`).to.be.oneOf([column, column + 1]);
				}
			}
		});
	});

	it('creates the editor on the next connect when removed while loading', async () => {
		const rejections: unknown[] = [];
		const onRejection = (event: PromiseRejectionEvent) => rejections.push(event.reason);
		window.addEventListener('unhandledrejection', onRejection);

		try {
			const container = await fixture<HTMLDivElement>(html`<div></div>`);
			const element = document.createElement('umb-code-editor');
			container.appendChild(element);
			await element.updateComplete;
			element.remove();

			await import('@umbraco-cms/backoffice/external/monaco-editor');
			await import('../code-editor.controller.js');
			await aTimeout(50);

			expect(rejections).to.be.empty;

			const loaded = oneEvent(element, 'loaded');
			container.appendChild(element);
			await loaded;

			expect(element.editor?.monacoEditor).to.exist;
		} finally {
			window.removeEventListener('unhandledrejection', onRejection);
		}
	});
});
