import { UmbPersistentModalDialogElement } from './persistent-modal-dialog.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { userEvent } from 'vitest/browser';
import { UUIModalDialogElement } from '@umbraco-cms/backoffice/external/uui';

describe('UmbPersistentModalDialogElement', () => {
	let element: UmbPersistentModalDialogElement;
	let dialog: HTMLDialogElement;

	beforeEach(async () => {
		element = await fixture(html`<umb-persistent-modal-dialog></umb-persistent-modal-dialog>`);
		dialog = element.shadowRoot!.querySelector('dialog')!;
	});

	afterEach(() => {
		if (!element.isClosing) {
			element.forceClose();
		}
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbPersistentModalDialogElement);
	});

	it('extends UUIModalDialogElement', () => {
		expect(element).to.be.instanceOf(UUIModalDialogElement);
	});

	it('auto-opens the dialog after first update', () => {
		expect(element.isOpen).to.equal(true);
		expect(dialog.open).to.equal(true);
	});

	it('is not closable', () => {
		expect(element.closable).to.equal(false);
	});

	it('stays open on repeated Escape', async () => {
		await userEvent.keyboard('{Escape}');
		await userEvent.keyboard('{Escape}');

		expect(element.isOpen).to.equal(true);
		expect(dialog.open).to.equal(true);
	});

	it('closes when forceClose is called', () => {
		element.forceClose();
		expect(element.isOpen).to.equal(false);
		expect(element.isClosing).to.equal(true);
	});
});
