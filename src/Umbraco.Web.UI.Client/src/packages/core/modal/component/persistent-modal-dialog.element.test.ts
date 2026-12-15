import { UmbPersistentModalDialogElement } from './persistent-modal-dialog.element.js';
import { expect, fixture, html } from '@open-wc/testing';
import { sendKeys } from '@web/test-runner-commands';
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
		await sendKeys({ press: 'Escape' });
		await sendKeys({ press: 'Escape' });

		expect(element.isOpen).to.equal(true);
		expect(dialog.open).to.equal(true);
	});

	it('closes when forceClose is called', () => {
		element.forceClose();
		expect(element.isOpen).to.equal(false);
		expect(element.isClosing).to.equal(true);
	});
});
