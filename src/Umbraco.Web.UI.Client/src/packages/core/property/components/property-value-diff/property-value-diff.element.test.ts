import { UmbPropertyValueDiffElement } from './property-value-diff.element.js';
import { expect, fixture, html } from '@open-wc/testing';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';
import type { UmbPropertyValueDiffModel } from '../../property-value-diff/types.js';

const entries: UmbPropertyValueDiffModel = {
	type: 'entries',
	changed: true,
	entries: [
		{
			key: 'a',
			kind: 'changed',
			path: [{ name: 'Section' }],
			label: { name: 'Text', excerpt: 'Welcome' },
			properties: [
				{
					alias: 'headline',
					label: 'Headline',
					diff: {
						type: 'text',
						changed: true,
						changes: [
							{ value: 'Welcome', count: 1, added: false, removed: false },
							{ value: ' home', count: 1, added: false, removed: true },
							{ value: ' to licensing', count: 1, added: true, removed: false },
						],
					},
				},
			],
		},
		{
			key: 'b',
			kind: 'removed',
			path: [],
			label: { name: 'Card', id: 'card-key' },
			properties: [],
			content: [{ depth: 0, label: 'Title', text: 'Fees' }],
		},
	],
};

describe('UmbPropertyValueDiffElement', () => {
	let element: UmbPropertyValueDiffElement;

	beforeEach(async () => {
		element = await fixture(html`<umb-property-value-diff .diff=${entries}></umb-property-value-diff>`);
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbPropertyValueDiffElement);
	});

	it('lists one item per entry', () => {
		expect(element.shadowRoot!.querySelectorAll('li.entry')).to.have.lengthOf(2);
	});

	it('marks removed and added text', () => {
		const changed = element.shadowRoot!.querySelector('li.changed')!;
		expect(changed.querySelector('del')!.textContent).to.equal(' home');
		expect(changed.querySelector('ins')!.textContent).to.equal(' to licensing');
	});

	it('shows the excerpt and the key a label is given', () => {
		expect(element.shadowRoot!.querySelector('li.changed .excerpt')!.textContent).to.equal('“Welcome”');
		expect(element.shadowRoot!.querySelector('li.removed .id')!.textContent).to.equal('card-key');
	});

	it('shows the content of a removed part as removed', () => {
		expect(element.shadowRoot!.querySelector('li.removed .content del')!.textContent).to.equal('Fees');
	});

	it('shortens long unchanged text around a change', async () => {
		const long = 'word '.repeat(100);
		element.diff = {
			type: 'text',
			changed: true,
			changes: [
				{ value: long, count: 1, added: false, removed: false },
				{ value: 'new', count: 1, added: true, removed: false },
			],
		};
		await element.updateComplete;
		expect(element.shadowRoot!.querySelector('.text')!.textContent!.length).to.be.lessThan(long.length);
	});

	it('shows a long unchanged text in full', async () => {
		const long = 'word '.repeat(100);
		element.diff = { type: 'text', changed: false, changes: [{ value: long, count: 1, added: false, removed: false }] };
		await element.updateComplete;
		expect(element.shadowRoot!.querySelector('.text')!.textContent).to.equal(long);
	});

	it('shows changes to the value itself beside its parts', async () => {
		element.diff = {
			...entries,
			properties: [{ alias: 'markup', label: 'Text', diff: { type: 'text', changed: true, changes: [] } }],
		};
		await element.updateComplete;
		expect(element.shadowRoot!.querySelector('dl.properties dt')!.textContent).to.equal('Text');
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await expect(element).shadowDom.to.be.accessible(defaultA11yConfig);
		});
	}
});
