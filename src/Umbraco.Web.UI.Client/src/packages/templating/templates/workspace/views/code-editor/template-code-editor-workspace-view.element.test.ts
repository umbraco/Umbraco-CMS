import { UmbTemplateCodeEditorWorkspaceViewElement } from './template-code-editor-workspace-view.element.js';
import { expect } from 'vitest';
import { fixture, html, oneEvent } from '@open-wc/testing-helpers';

describe('UmbTemplateCodeEditorWorkspaceViewElement', () => {
	it('disables the insert actions until the code editor has loaded', async () => {
		const element = await fixture<UmbTemplateCodeEditorWorkspaceViewElement>(
			html`<umb-template-code-editor-workspace-view></umb-template-code-editor-workspace-view>`,
		);
		const root = element.shadowRoot!;
		const isDisabled = (selector: string) => root.querySelector(selector)!.hasAttribute('disabled');
		const selectors = ['umb-templating-insert-menu', '#query-builder-button', '#sections-button'];

		expect(selectors.map(isDisabled)).to.deep.equal([true, true, true]);

		await oneEvent(root.querySelector('umb-code-editor')!, 'loaded');
		await element.updateComplete;

		expect(selectors.map(isDisabled)).to.deep.equal([false, false, false]);
	});
});
