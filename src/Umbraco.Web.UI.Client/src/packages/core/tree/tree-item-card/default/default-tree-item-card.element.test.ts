import { UmbDefaultTreeItemCardElement } from './default-tree-item-card.element.js';
import type { UmbTreeItemCardApi } from '../types.js';
import type { UmbTreeItemModel } from '../../types.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { UmbBooleanState, UmbStringState } from '@umbraco-cms/backoffice/observable-api';

class UmbTestTreeItemCardApi {
	#isSelectable = new UmbBooleanState(false);
	readonly isSelectable = this.#isSelectable.asObservable();

	#isSelectableContext = new UmbBooleanState(false);
	readonly isSelectableContext = this.#isSelectableContext.asObservable();

	#selectOnly = new UmbBooleanState(false);
	readonly selectOnly = this.#selectOnly.asObservable();

	#isSelected = new UmbBooleanState(false);
	readonly isSelected = this.#isSelected.asObservable();

	#isActive = new UmbBooleanState(false);
	readonly isActive = this.#isActive.asObservable();

	#hasChildren = new UmbBooleanState(false);
	readonly hasChildren = this.#hasChildren.asObservable();

	#noAccess = new UmbBooleanState(false);
	readonly noAccess = this.#noAccess.asObservable();

	#path = new UmbStringState('');
	readonly path = this.#path.asObservable();

	#hasActions = new UmbBooleanState(false);
	readonly hasActions = this.#hasActions.asObservable();

	setSelectableContext(value: boolean) {
		this.#isSelectableContext.setValue(value);
		this.#isSelectable.setValue(value);
	}

	setSelectable(value: boolean) {
		this.#isSelectable.setValue(value);
	}

	setNoAccess(value: boolean) {
		this.#noAccess.setValue(value);
	}

	setSelectOnly(value: boolean) {
		this.#selectOnly.setValue(value);
	}

	setHasChildren(value: boolean) {
		this.#hasChildren.setValue(value);
	}

	calls: Array<string> = [];
	open() {
		this.calls.push('open');
	}
	select() {
		this.calls.push('select');
	}
	deselect() {
		this.calls.push('deselect');
	}
}

const item: UmbTreeItemModel = {
	unique: 'a-1',
	entityType: 'type-a',
	name: 'A1',
	hasChildren: false,
	isFolder: false,
	parent: { unique: null, entityType: 'type-a' },
};

describe('UmbDefaultTreeItemCardElement', () => {
	let element: UmbDefaultTreeItemCardElement;
	let api: UmbTestTreeItemCardApi;

	beforeEach(async () => {
		element = await fixture(html`<umb-default-tree-item-card></umb-default-tree-item-card>`);
		api = new UmbTestTreeItemCardApi();
		element.item = item;
		element.api = api as unknown as UmbTreeItemCardApi;
		await element.updateComplete;
	});

	function isSelectOnly(): boolean {
		return element.shadowRoot!.querySelector('umb-figure-card')!.hasAttribute('select-only');
	}

	function getOpenButton(): HTMLElement | null {
		return element.shadowRoot!.querySelector('[data-mark="card:open"]');
	}

	/**
	 * Clicks the element the browser hit-tests at the centre of the target, as a pointer would.
	 * @param {Element} target - The element to click the centre of.
	 */
	function clickCentreOf(target: Element) {
		const rect = target.getBoundingClientRect();
		const [x, y] = [rect.left + rect.width / 2, rect.top + rect.height / 2];
		let hit = document.elementFromPoint(x, y);
		while (hit?.shadowRoot) {
			const inner = hit.shadowRoot.elementFromPoint(x, y);
			if (!inner || inner === hit) break;
			hit = inner;
		}
		(hit as HTMLElement).click();
	}

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbDefaultTreeItemCardElement);
	});

	it('is not select-only outside a selectable context', async () => {
		await element.updateComplete;
		expect(isSelectOnly()).to.be.false;
	});

	it('is select-only for an item without children in a selectable context', async () => {
		api.setSelectableContext(true);
		await element.updateComplete;

		expect(isSelectOnly()).to.be.true;
	});

	it('is select-only for a selectable item with children in a selectable context', async () => {
		api.setSelectableContext(true);
		api.setHasChildren(true);
		await element.updateComplete;

		expect(isSelectOnly()).to.be.true;
	});

	it('is not select-only for an item with children that cannot be selected', async () => {
		api.setSelectableContext(true);
		api.setSelectable(false);
		api.setSelectOnly(true);
		api.setHasChildren(true);
		await element.updateComplete;

		expect(isSelectOnly()).to.be.false;
		expect(getOpenButton()).to.be.null;
	});

	it('is not select-only for an item with children the user has no access to', async () => {
		api.setSelectableContext(true);
		api.setHasChildren(true);
		api.setNoAccess(true);
		await element.updateComplete;

		expect(isSelectOnly()).to.be.false;
		expect(getOpenButton()).to.be.null;
	});

	describe('a click on a selectable item in a selectable context', () => {
		for (const hasChildren of [false, true]) {
			it(`selects the item ${hasChildren ? 'with' : 'without'} children`, async () => {
				api.setSelectableContext(true);
				api.setHasChildren(hasChildren);
				await element.updateComplete;

				const card = element.shadowRoot!.querySelector('umb-figure-card')!;
				await card.updateComplete;
				clickCentreOf(card.shadowRoot!.querySelector('#name')!);

				expect(api.calls).to.deep.equal(['select']);
			});
		}
	});

	describe('the open button', () => {
		it('opens a selectable item with children without selecting it', async () => {
			api.setSelectableContext(true);
			api.setHasChildren(true);
			await element.updateComplete;
			await element.shadowRoot!.querySelector('umb-figure-card')!.updateComplete;

			clickCentreOf(getOpenButton()!);

			expect(api.calls).to.deep.equal(['open']);
		});

		it('is not rendered for an item without children', async () => {
			api.setSelectableContext(true);
			await element.updateComplete;

			expect(getOpenButton()).to.be.null;
		});

		it('is not rendered outside a selectable context', async () => {
			api.setHasChildren(true);
			await element.updateComplete;

			expect(getOpenButton()).to.be.null;
		});
	});
});
