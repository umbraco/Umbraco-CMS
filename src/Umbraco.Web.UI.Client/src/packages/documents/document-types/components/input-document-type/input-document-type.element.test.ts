import { UmbInputDocumentTypeElement } from './input-document-type.element.js';
import { UMB_DOCUMENT_TYPE_ITEM_REPOSITORY_ALIAS } from '../../repository/item/constants.js';
import { expect } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { provideTestModalManager, registerTestItemRepository } from '@umbraco-cms/internal/test-utils';

describe('UmbInputDocumentTypeElement', () => {
	it('is defined with its own instance', async () => {
		const element = await fixture(html`<umb-input-document-type></umb-input-document-type>`);
		expect(element).to.be.instanceOf(UmbInputDocumentTypeElement);
	});

	describe('replace action', () => {
		let unregisterRepository: () => void;

		beforeAll(() => {
			unregisterRepository = registerTestItemRepository(UMB_DOCUMENT_TYPE_ITEM_REPOSITORY_ALIAS, (unique) => ({
				unique,
				entityType: 'document-type',
				name: `Item ${unique}`,
				icon: 'icon-document',
			}));
		});

		afterAll(() => unregisterRepository());

		const setup = async (max: number) => {
			const host = await fixture<HTMLElement>(html`<div></div>`);
			const opened = provideTestModalManager(host, { selection: ['b'] });
			const input = document.createElement('umb-input-document-type');
			input.max = max;
			input.selection = ['a'];
			host.appendChild(input);
			await waitUntil(() => input.shadowRoot?.querySelector('uui-action-bar'), 'the picked item was not rendered');
			return { input, opened };
		};

		const replaceButton = (input: UmbInputDocumentTypeElement) =>
			input.shadowRoot!.querySelector<HTMLElement>(
				`uui-action-bar uui-button[label="${input.localize.term('actions_replace')}"]`,
			);

		it('replaces the only item with the one picked, when a single item is allowed', async () => {
			const { input, opened } = await setup(1);
			expect(replaceButton(input), 'replace button').to.exist;

			replaceButton(input)!.click();
			await waitUntil(() => input.selection[0] === 'b', 'the item was not changed');

			expect(opened).to.have.lengthOf(1);
			expect(input.selection).to.deep.equal(['b']);
		});

		it('does not offer replace when more than one item is allowed', async () => {
			const { input } = await setup(2);
			expect(replaceButton(input)).to.be.null;
		});
	});
});
