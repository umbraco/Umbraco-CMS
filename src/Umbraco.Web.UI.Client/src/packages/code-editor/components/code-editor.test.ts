import { UmbCodeEditorElement } from './code-editor.element.js';
import { expect } from 'vitest';
import { aTimeout, fixture, html, oneEvent } from '@open-wc/testing-helpers';

describe('UmbCodeEditorElement', () => {
	it('lays out the editor left to right in a right-to-left document', async () => {
		const container = await fixture<HTMLDivElement>(html`<div dir="rtl"><umb-code-editor></umb-code-editor></div>`);
		const element = container.querySelector<UmbCodeEditorElement>('umb-code-editor')!;
		await element.updateComplete;

		expect(getComputedStyle(element.shadowRoot!.querySelector('#editor-container')!).direction).to.equal('ltr');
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
