import { UmbInputCalendarDurationElement } from './input-calendar-duration.element.js';
import { expect } from 'vitest';
import { fixture, html, oneEvent } from '@open-wc/testing-helpers';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';
import type { UUIInputElement } from '@umbraco-cms/backoffice/external/uui';

describe('UmbInputCalendarDurationElement', () => {
	let element: UmbInputCalendarDurationElement;

	beforeEach(async () => {
		element = await fixture(html`<umb-input-calendar-duration></umb-input-calendar-duration>`);
	});

	function inputs() {
		return Array.from(element.shadowRoot!.querySelectorAll<UUIInputElement>('uui-input'));
	}

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbInputCalendarDurationElement);
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await expect(element).shadowDom.to.be.accessible(defaultA11yConfig);
		});
	}

	it('shows each part of the value in its own field', async () => {
		element.value = 'P1Y2M3DT4H';
		await element.updateComplete;

		expect(inputs().map((input) => input.value)).to.deep.equal(['1', '2', '3', '4']);
		expect(element.value).to.equal('P1Y2M3DT4H');
	});

	it('is undefined while every field is empty', () => {
		expect(element.value).to.be.undefined;
	});

	it('round-trips P0D', async () => {
		element.value = 'P0D';
		await element.updateComplete;

		expect(element.value).to.equal('P0D');
	});

	it('shows empty fields for a value that does not parse', async () => {
		element.value = '7d';
		await element.updateComplete;

		expect(inputs().map((input) => input.value)).to.deep.equal(['', '', '', '']);
		expect(element.value).to.be.undefined;
	});

	it('formats an edit, counting empty fields as zero, and dispatches a change event', async () => {
		const hours = inputs()[3];
		hours.value = '2';
		const changed = oneEvent(element, 'change');
		hours.dispatchEvent(new InputEvent('input'));
		await changed;

		expect(element.value).to.equal('PT2H');
	});

	it('keeps a zero month when the value is written back unchanged', async () => {
		const months = inputs()[1];
		months.value = '0';
		months.dispatchEvent(new InputEvent('input'));
		await element.updateComplete;
		element.value = element.value;
		await element.updateComplete;

		expect(inputs()[1].value).to.equal('0');
		expect(inputs()[3].value).to.equal('');
	});

	it('keeps a zero day when the value is written back unchanged', async () => {
		element.value = 'P1M';
		await element.updateComplete;
		const days = inputs()[3];
		days.value = '0';
		days.dispatchEvent(new InputEvent('input'));
		await element.updateComplete;
		element.value = element.value;
		await element.updateComplete;

		expect(inputs()[3].value).to.equal('0');
	});

	it('passes readonly to every field', async () => {
		element.readonly = true;
		await element.updateComplete;

		expect(inputs().every((input) => input.readonly)).to.be.true;
	});

	it('is invalid when required and empty', async () => {
		element.required = true;
		await element.updateComplete;

		expect(element.checkValidity()).to.be.false;
	});

	it('is invalid for a zero duration only when it must be positive', async () => {
		element.value = 'P0D';
		await element.updateComplete;
		expect(element.checkValidity()).to.be.true;

		element.positive = true;
		await element.updateComplete;
		expect(element.checkValidity()).to.be.false;

		type(3, '1');
		await element.updateComplete;
		expect(element.checkValidity()).to.be.true;
	});

	it('names the group of fields after its label', async () => {
		element.label = 'Keep within';
		await element.updateComplete;

		expect(element.shadowRoot!.querySelector('[role="group"]')!.getAttribute('aria-label')).to.equal('Keep within');
	});

	function type(index: number, text: string) {
		const input = inputs()[index];
		input.value = text;
		input.dispatchEvent(new InputEvent('input'));
	}

	it('does not throw and is invalid for a number above the supported range', async () => {
		type(0, '2147483648');
		await element.updateComplete;

		expect(() => element.value).to.not.throw();
		expect(element.value).to.be.undefined;
		expect(element.checkValidity()).to.be.false;
	});

	it('accepts the largest supported number', async () => {
		type(0, '2147483647');
		await element.updateComplete;

		expect(element.value).to.equal('P2147483647Y');
		expect(element.checkValidity()).to.be.true;
	});

	it('is undefined and invalid for a decimal or a negative number', async () => {
		for (const text of ['1.5', '-1']) {
			type(1, text);
			await element.updateComplete;

			expect(element.value, text).to.be.undefined;
			expect(element.checkValidity(), text).to.be.false;
		}
	});

	it('keeps the text of an invalid part', async () => {
		for (const text of ['10.55', '-14', '2147483648']) {
			type(1, text);
			await element.updateComplete;
			await inputs()[1].updateComplete;

			expect(inputs()[1].value, text).to.equal(text);
		}
	});

	it('keeps the text of an invalid part when another part changes', async () => {
		type(1, '10.55');
		await element.updateComplete;
		type(2, '3');
		await element.updateComplete;

		expect(inputs().map((input) => input.value)).to.deep.equal(['', '10.55', '3', '']);
		expect(element.value).to.be.undefined;
	});

	it('is valid again once the invalid part is corrected', async () => {
		type(1, '-1');
		type(1, '3');
		await element.updateComplete;

		expect(element.value).to.equal('P3M');
		expect(element.checkValidity()).to.be.true;
	});

	it('is undefined after every field is cleared', async () => {
		element.value = 'P1M';
		await element.updateComplete;
		type(1, '');
		await element.updateComplete;

		expect(element.value).to.be.undefined;
	});

	it('keeps every field and unit within its own width', async () => {
		element.style.width = '12em';
		await element.updateComplete;
		const bounds = element.getBoundingClientRect();
		const units = Array.from(element.shadowRoot!.querySelectorAll('.unit'));

		for (const input of inputs()) {
			const rect = input.getBoundingClientRect();
			expect(rect.left).to.be.closeTo(bounds.left, 1);
			expect(rect.right).to.be.closeTo(bounds.right, 1);
		}
		expect(units).to.have.lengthOf(4);
		for (const unit of units) {
			expect(unit.getBoundingClientRect().right).to.be.lessThan(bounds.right);
		}
	});

	for (const [width, columns] of [
		['12em', 1],
		['17em', 1],
		['19em', 2],
		['35em', 2],
		['38em', 4],
	] as const) {
		it(`lays the fields out in ${columns} column(s) at ${width}`, async () => {
			element.style.width = width;
			await element.updateComplete;
			const rects = inputs().map((input) => input.getBoundingClientRect());

			expect(new Set(rects.map((rect) => Math.round(rect.left))).size).to.equal(columns);
			expect(Math.max(...rects.map((rect) => rect.right))).to.be.at.most(element.getBoundingClientRect().right + 1);
		});
	}
});
