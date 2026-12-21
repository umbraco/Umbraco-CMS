import { UmbPartialViewCodeEditorWorkspaceViewElement } from './partial-view-code-editor-workspace-view.element.js';
import { expect } from 'vitest';
import { fixture, html, oneEvent } from '@open-wc/testing-helpers';

describe('UmbPartialViewCodeEditorWorkspaceViewElement', () => {
	it('disables the insert actions until the code editor has loaded', async () => {
		const element = await fixture<UmbPartialViewCodeEditorWorkspaceViewElement>(
			html`<umb-partial-view-code-editor-workspace-view></umb-partial-view-code-editor-workspace-view>`,
		);
		const root = element.shadowRoot!;
		const isDisabled = (selector: string) => root.querySelector(selector)!.hasAttribute('disabled');
		const selectors = ['umb-templating-insert-menu', '#query-builder-button'];

		expect(selectors.map(isDisabled)).to.deep.equal([true, true]);

		await oneEvent(root.querySelector('umb-code-editor')!, 'loaded');
		await element.updateComplete;

		expect(selectors.map(isDisabled)).to.deep.equal([false, false]);
	});
});
