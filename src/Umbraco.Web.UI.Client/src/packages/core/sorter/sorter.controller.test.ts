import { UmbSorterController } from './sorter.controller.js';
import { expect } from 'vitest';
import { aTimeout, fixture, html, nextFrame } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';

@customElement('test-my-sorter')
class UmbSorterTestElement extends UmbLitElement {
	sorter = new UmbSorterController<string, HTMLElement>(this, {
		getUniqueOfElement: (element) => {
			return element.id;
		},
		getUniqueOfModel: (modelEntry) => {
			return modelEntry;
		},
		identifier: 'umb.sorter-identifier.test', // Lower case, as the types of a DataTransfer always are.
		itemSelector: '.item',
		containerSelector: '#container',
		disabledItemSelector: '.disabled',
		onRequestDrop: async ({ unique }) => unique,
		requestExternalRemove: async () => true,
		requestExternalInsert: async () => true,
		// TODO: In theory missing model change callback? [NL]
	});

	getAllItems() {
		return Array.from(this.shadowRoot!.querySelectorAll('.item')) as HTMLElement[];
	}

	getSortableItems() {
		return Array.from(this.shadowRoot!.querySelectorAll('.item:not(.disabled')) as HTMLElement[];
	}

	getDisabledItems() {
		return Array.from(this.shadowRoot!.querySelectorAll('.item.disabled')) as HTMLElement[];
	}

	override render() {
		return html`<div id="container">
			<div id="1" class="item">Item 1</div>
			<div id="2" class="item">Item 2</div>
			<div id="3" class="item disabled">Item 3</div>
			<div id="4" class="item">Item 4</div>
		</div>`;
	}
}

describe('UmbSorterController', () => {
	let element: UmbSorterTestElement;

	beforeEach(async () => {
		element = await fixture(html`<test-my-sorter></test-my-sorter>`);
		//await aTimeout(10);
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbSorterTestElement);
		expect(element.sorter).to.be.instanceOf(UmbSorterController);
	});

	describe('Public API', () => {
		describe('methods', () => {
			it('has a enable method', () => {
				expect(element.sorter).to.have.property('enable').that.is.a('function');
			});

			it('has a disable method', () => {
				expect(element.sorter).to.have.property('disable').that.is.a('function');
			});

			it('has a setModel method', () => {
				expect(element.sorter).to.have.property('setModel').that.is.a('function');
			});

			it('has a hasItem method', () => {
				expect(element.sorter).to.have.property('hasItem').that.is.a('function');
			});

			it('has a getItem method', () => {
				expect(element.sorter).to.have.property('getItem').that.is.a('function');
			});

			it('has a setupItem method', () => {
				expect(element.sorter).to.have.property('setupItem').that.is.a('function');
			});

			it('has a destroyItem method', () => {
				expect(element.sorter).to.have.property('destroyItem').that.is.a('function');
			});

			it('has a hasOtherItemsThan method', () => {
				expect(element.sorter).to.have.property('hasOtherItemsThan').that.is.a('function');
			});

			it('has a moveItemInModel method', () => {
				expect(element.sorter).to.have.property('moveItemInModel').that.is.a('function');
			});

			it('has a updateAllowIndication method', () => {
				expect(element.sorter).to.have.property('updateAllowIndication').that.is.a('function');
			});

			it('has a removeAllowIndication method', () => {
				expect(element.sorter).to.have.property('removeAllowIndication').that.is.a('function');
			});

			it('has a notifyDisallowed method', () => {
				expect(element.sorter).to.have.property('notifyDisallowed').that.is.a('function');
			});

			it('has a notifyRequestMove method', () => {
				expect(element.sorter).to.have.property('notifyRequestMove').that.is.a('function');
			});

			it('has a destroy method', () => {
				expect(element.sorter).to.have.property('destroy').that.is.a('function');
			});
		});
	});

	describe('Init', () => {
		it('should find all items', () => {
			const items = element.getAllItems();
			expect(items.length).to.equal(4);
		});

		it('sets all allowed draggable items to draggable="false"', async () => {
			const items = element.getSortableItems();
			expect(items.length).to.equal(3);
			await aTimeout(100);
			items.forEach((item) => {
				expect(item.draggable).to.be.false;
			});
		});

		it('sets all disabled items non draggable', async () => {
			const items = element.getDisabledItems();
			expect(items.length).to.equal(1);
			await aTimeout(100);
			items.forEach((item) => {
				expect(item.draggable).to.be.false;
			});
		});
	});

	describe('disable', () => {
		it('sets all items to non draggable', async () => {
			element.sorter.disable();
			const items = element.getAllItems();
			await aTimeout(100);
			items.forEach((item) => {
				expect(item.draggable).to.be.false;
			});
		});

		it('keeps items non draggable when disabled right after connecting', async () => {
			const freshElement = document.createElement('test-my-sorter') as UmbSorterTestElement;
			document.body.appendChild(freshElement);
			freshElement.sorter.disable();
			await aTimeout(100);

			const item = freshElement.getSortableItems()[0];
			item.dispatchEvent(new MouseEvent('mousedown', { bubbles: true, composed: true, button: 0 }));
			expect(item.draggable).to.be.false;

			freshElement.remove();
		});
	});

	describe('enable', () => {
		it('sets all allowed items to draggable="false"', async () => {
			const items = element.getSortableItems();
			expect(items.length).to.equal(3);

			await aTimeout(100);
			await element.updateComplete;

			// Expect all items to be draggable
			items.forEach((item) => {
				expect(item.draggable).to.be.false;
			});
		});

		it('sets all disabled items non draggable', async () => {
			const items = element.getDisabledItems();
			expect(items.length).to.equal(1);
			await aTimeout(100);
			items.forEach((item) => {
				expect(item.draggable).to.be.false;
			});
		});
	});

	describe('setModel & getModel', () => {
		it('it sets the model', () => {
			const model = ['1', '2', '3', '4'];
			element.sorter.setModel(model);
			expect(element.sorter.getModel()).to.deep.equal(model);
		});
	});

	describe('hasItem', () => {
		beforeEach(() => {
			element.sorter.setModel(['1', '2', '3', '4']);
		});

		it('returns true if item exists', () => {
			expect(element.sorter.hasItem('1')).to.be.true;
		});

		it('returns false if item does not exist', () => {
			expect(element.sorter.hasItem('5')).to.be.false;
		});
	});

	describe('getItem', () => {
		beforeEach(() => {
			element.sorter.setModel(['1', '2', '3', '4']);
		});

		it('returns the item if it exists', () => {
			expect(element.sorter.getItem('1')).to.equal('1');
		});

		it('returns undefined if item does not exist', () => {
			expect(element.sorter.getItem('5')).to.be.undefined;
		});
	});

	describe('cancelled drag', () => {
		// Drags item 2, moves it live to `liveIndex`, then releases it where no drop is accepted.
		async function dragAndCancel(liveIndex: number) {
			element.sorter.setModel(['1', '2', '3', '4']);
			await aTimeout(10); // Let the sorter set up its items.
			const item = element.shadowRoot!.getElementById('2')!;
			item.dispatchEvent(new DragEvent('dragstart', { dataTransfer: new DataTransfer(), bubbles: true }));
			await element.sorter.moveItemInModel(liveIndex, element.sorter);
			// A DataTransfer that was never dropped has the dropEffect 'none'.
			item.dispatchEvent(new DragEvent('dragend', { dataTransfer: new DataTransfer(), bubbles: true }));
			await aTimeout(0);
		}

		it.each([
			{ name: 'reverts an item that was moved above its original position', liveIndex: 0 },
			{ name: 'reverts an item that was moved below its original position', liveIndex: 4 },
			{ name: 'reverts an item that was moved with the end-of-list index', liveIndex: -1 },
			{ name: 'keeps the position of an item that was not moved', liveIndex: 1 },
		])('$name', async ({ liveIndex }) => {
			await dragAndCancel(liveIndex);
			expect(element.sorter.getModel()).to.deep.equal(['1', '2', '3', '4']);
		});

		it('reverts an item each time a drag of it is cancelled', async () => {
			await dragAndCancel(0);
			await dragAndCancel(0);
			expect(element.sorter.getModel()).to.deep.equal(['1', '2', '3', '4']);
		});
	});

	describe('native drag', () => {
		it('accepts an incoming item while the drag data is read-only', async () => {
			element.sorter.setModel(['1', '2', '3', '4']);
			await nextFrame(); // Let the sorter set up its container.

			const dataTransfer = new DataTransfer();
			dataTransfer.setData(`text/umb-sorter-identifier#${element.sorter.identifier.toString()}`, 'true');
			dataTransfer.setData('text/umb-sorter-item-unique#5', 'true');
			// Outside dragstart, Firefox throws on a write to the drag data, where other browsers ignore it (#21360).
			dataTransfer.setData = () => {
				throw new DOMException('Modifications are not allowed', 'NoModificationAllowedError');
			};

			const item = element.shadowRoot!.getElementById('1')!;
			const { x, y } = item.getBoundingClientRect();
			const dragOver = new DragEvent('dragover', {
				dataTransfer,
				bubbles: true,
				cancelable: true,
				clientX: x + 1,
				clientY: y + 1,
			});
			item.dispatchEvent(dragOver);
			await aTimeout(0);
			item.dispatchEvent(new DragEvent('drop', { dataTransfer, bubbles: true }));

			expect(dragOver.defaultPrevented).to.be.true;
			expect(element.sorter.getModel()).to.deep.equal(['5', '1', '2', '3', '4']);
		});
	});
});
