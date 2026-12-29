import { UmbDocumentTypeHistoryCleanupElement } from './document-type-history-cleanup.element.js';
import type { UmbDocumentTypeCleanupModel } from '../../../../types.js';
import type { UmbDocumentTypeCleanupConfigurationModel } from '../../../../configuration/types.js';
import { expect } from 'vitest';
import { aTimeout, fixture, html, oneEvent } from '@open-wc/testing-helpers';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';
import { UUIBooleanInputEvent } from '@umbraco-cms/backoffice/external/uui';
import type { UUIBooleanInputElement, UUISelectElement } from '@umbraco-cms/backoffice/external/uui';
import { UmbChangeEvent } from '@umbraco-cms/backoffice/event';
import { UmbValidationContext } from '@umbraco-cms/backoffice/validation';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import type { UmbInputCalendarDurationElement } from '@umbraco-cms/backoffice/components';
import { umbLocalizationManager, type UmbLocalizationSet } from '@umbraco-cms/backoffice/localization-api';

@customElement('umb-test-history-cleanup-validation-host')
class UmbTestHistoryCleanupValidationHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	readonly validation = new UmbValidationContext(this);
}

const configuration: UmbDocumentTypeCleanupConfigurationModel = {
	enableCleanup: true,
	inherited: { keepLast: 4, keepWithin: 'P7D', keepWithinDaily: 'P90D' },
	configured: { keepWithinMonthly: 'P6M' },
};

describe('UmbDocumentTypeHistoryCleanupElement', () => {
	let element: UmbDocumentTypeHistoryCleanupElement;

	beforeAll(() => {
		const localization: UmbLocalizationSet = {
			$code: 'en',
			$dir: 'ltr',
			contentTypeEditor_historyCleanupRuleInherit: 'Inherit',
			contentTypeEditor_historyCleanupRuleInheritValue: 'Inherit (%0%)',
			contentTypeEditor_historyCleanupRuleOff: 'Off',
			contentTypeEditor_historyCleanupRuleKeepAll: 'Keep all',
			contentTypeEditor_historyCleanupRuleCustom: 'Custom',
			contentTypeEditor_historyCleanupSetInConfiguration: 'Set in configuration',
			calendarDuration_positive: 'longer than zero',
			validation_numberInteger: 'whole number',
			validation_numberMinimum: 'at least %0%',
			validation_numberMaximum: 'at most %0%',
		};
		umbLocalizationManager.registerLocalization(localization);
	});

	async function render(value: UmbDocumentTypeCleanupModel, config = configuration) {
		element = await fixture(
			html`<umb-document-type-history-cleanup
				.value=${value}
				.configuration=${config}></umb-document-type-history-cleanup>`,
		);
	}

	const PERIODS: Record<string, string> = {
		Hourly: 'hourly',
		Daily: 'daily',
		Weekly: 'weekly',
		Monthly: 'monthly',
		Yearly: 'yearly',
	};

	function button(period: string) {
		return element.shadowRoot!.querySelector<HTMLElement>(`button[data-period="${period}"]`);
	}

	async function edit(rule: string) {
		const suffix = Object.keys(PERIODS).find((key) => rule.endsWith(key));
		button(suffix ? PERIODS[suffix] : 'everyVersion')!.click();
		await element.updateComplete;
	}

	function summary(rule: string) {
		return element.shadowRoot!.querySelector<HTMLElement>(`[data-summary="${rule}"]`)!;
	}

	function text(rule: string) {
		return summary(rule).querySelector('span')!.innerText.trim();
	}

	function select(rule: string) {
		return element.shadowRoot!.querySelector<UUISelectElement>(`uui-select[data-rule="${rule}"]`)!;
	}

	async function choose(rule: string, state: string) {
		await edit(rule);
		const target = select(rule);
		target.value = state;
		const changed = oneEvent(element, 'change');
		target.dispatchEvent(new Event('change'));
		await changed;
	}

	it('is defined with its own instance', async () => {
		await render({ preventCleanup: false });
		expect(element).to.be.instanceOf(UmbDocumentTypeHistoryCleanupElement);
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await render({ preventCleanup: false });
			await expect(element).shadowDom.to.be.accessible(defaultA11yConfig);
		});
	}

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit while editing', async () => {
			await render({ preventCleanup: false, keepDaily: 3, keepWithinDaily: 'P1M' });
			await edit('keepDaily');
			await expect(element).shadowDom.to.be.accessible(defaultA11yConfig);
		});
	}

	it('summarizes each rule', async () => {
		await render({ preventCleanup: false, keepLast: -1, keepDaily: 0, keepWeekly: 3, keepWithinYearly: 'P1Y6M' });

		expect(text('keepLast')).to.equal('Keep all');
		expect(text('keepDaily')).to.equal('Off');
		expect(text('keepWeekly')).to.equal('3');
		expect(text('keepHourly')).to.equal('Inherit (Off)');
		expect(text('keepWithin')).to.equal('Inherit (7 days)');
		expect(text('keepWithinYearly')).to.equal('1 year, 6 months');
	});

	it('gives every duration in the summary its saved notation as title', async () => {
		await render({ preventCleanup: false, keepWithinYearly: 'P1DT12H', keepWithinWeekly: 'P0D' });
		const title = (rule: string) => summary(rule).querySelector('span')!.title;

		expect(title('keepWithinYearly')).to.equal('P1DT12H');
		expect(title('keepWithinDaily')).to.equal('P90D');
		expect(title('keepWithinMonthly')).to.equal('P6M, Set in configuration');
		expect(title('keepWithinWeekly')).to.equal('');
	});

	it('edits one period at a time', async () => {
		await render({ preventCleanup: false });
		expect(!!element.shadowRoot!.querySelector('uui-select')).to.be.false;

		await edit('keepDaily');
		expect(!!select('keepWithinDaily')).to.be.true;
		expect(button('daily')!.getAttribute('aria-expanded')).to.equal('true');
		expect(button('yearly')!.getAttribute('aria-expanded')).to.equal('false');

		await edit('keepYearly');
		expect(!!select('keepWithinDaily')).to.be.false;
		expect(!!select('keepWithinYearly')).to.be.true;

		await edit('keepYearly');
		expect(!!element.shadowRoot!.querySelector('uui-select')).to.be.false;
	});

	it('keeps a period with an invalid field open', async () => {
		await render({ preventCleanup: false, keepDaily: 3 });
		await edit('keepDaily');
		const input = select('keepDaily').parentElement!.querySelector('uui-input')!;
		input.value = '';
		await input.updateComplete;

		await edit('keepYearly');

		expect(!!select('keepDaily')).to.be.true;
		expect(!!select('keepYearly')).to.be.false;
	});

	describe('validation', () => {
		let host: UmbTestHistoryCleanupValidationHostElement;

		beforeEach(async () => {
			host = await fixture(
				html`<umb-test-history-cleanup-validation-host>
					<umb-document-type-history-cleanup
						.value=${{ preventCleanup: false, keepDaily: 3, keepWithinDaily: 'P1M' }}
						.configuration=${configuration}></umb-document-type-history-cleanup>
				</umb-test-history-cleanup-validation-host>`,
			);
			element = host.querySelector('umb-document-type-history-cleanup')!;
			await edit('keepDaily');
		});

		async function isValid() {
			return host.validation.validate().then(
				() => true,
				() => false,
			);
		}

		it('is valid while every field is', async () => {
			expect(await isValid()).to.be.true;
		});

		for (const value of ['', '0', '1.5', '2147483648']) {
			it(`is invalid for the count "${value}"`, async () => {
				const input = select('keepDaily').parentElement!.querySelector('uui-input')!;
				input.value = value;
				await input.updateComplete;

				expect(await isValid()).to.be.false;
			});
		}

		for (const value of [undefined, 'P0D']) {
			it(`is invalid for the custom duration ${value}`, async () => {
				const input = duration('keepWithinDaily')!;
				input.value = value;
				await input.updateComplete;

				expect(await isValid()).to.be.false;
			});
		}

		function message(rule: string) {
			const wrapper = select(rule).parentElement!.querySelector('umb-form-validation-message')!;
			return wrapper.shadowRoot!.querySelector<HTMLElement>('#messages')!.innerText.trim();
		}

		for (const [value, expected] of [
			['1.5', 'whole number'],
			['0', 'at least 1'],
			['2147483648', 'at most 2147483647'],
		]) {
			it(`shows why the count "${value}" is invalid`, async () => {
				const input = select('keepDaily').parentElement!.querySelector('uui-input')!;
				input.value = value;
				await input.updateComplete;
				await isValid();
				await aTimeout(0);

				expect(message('keepDaily')).to.equal(expected);
			});
		}

		it('shows why a duration is invalid', async () => {
			const input = duration('keepWithinDaily')!;
			input.value = 'P0D';
			await input.updateComplete;
			await isValid();
			await aTimeout(0);

			expect(message('keepWithinDaily')).to.equal('longer than zero');
		});

		it('does not save a count above the maximum', async () => {
			const input = select('keepDaily').parentElement!.querySelector('uui-input')!;
			input.value = '2147483648';
			input.dispatchEvent(new Event('change'));

			expect(element.value.keepDaily).to.equal(3);
		});

		it('stays invalid after the element is removed, until it shows the last valid value again', async () => {
			const input = select('keepDaily').parentElement!.querySelector('uui-input')!;
			input.value = '';
			await input.updateComplete;
			expect(await isValid()).to.be.false;

			const value = element.value;
			element.remove();
			expect(await isValid()).to.be.false;

			element = document.createElement('umb-document-type-history-cleanup');
			element.value = value;
			element.configuration = configuration;
			host.append(element);
			await element.updateComplete;
			await aTimeout(0);

			expect(text('keepDaily')).to.equal('3');
			expect(await isValid()).to.be.true;
		});

		it('is valid again once the rule of an invalid field is locked', async () => {
			const input = select('keepDaily').parentElement!.querySelector('uui-input')!;
			input.value = '';
			await input.updateComplete;
			expect(await isValid()).to.be.false;

			element.configuration = { ...configuration, configured: { keepDaily: 5 } };
			await element.updateComplete;

			expect(await isValid()).to.be.true;
		});

		it('is valid again once the invalid field is no longer shown', async () => {
			const input = select('keepDaily').parentElement!.querySelector('uui-input')!;
			input.value = '';
			await input.updateComplete;
			expect(await isValid()).to.be.false;

			element.value = { ...element.value, keepDaily: null };
			await element.updateComplete;

			expect(await isValid()).to.be.true;
		});
	});

	it('updates the summary when a rule changes', async () => {
		await render({ preventCleanup: false });

		const height = () => summary('keepDaily').parentElement!.getBoundingClientRect().height;
		const inheritedHeight = height();
		await choose('keepDaily', 'all');
		await element.updateComplete;

		expect(text('keepDaily')).to.equal('Keep all');
		expect(height()).to.equal(inheritedHeight);
	});

	it('summarizes an inherited rule without a value while the configuration is not loaded', async () => {
		element = await fixture(
			html`<umb-document-type-history-cleanup .value=${{ preventCleanup: false }}></umb-document-type-history-cleanup>`,
		);

		expect(text('keepLast')).to.equal('Inherit');
		expect(text('keepWithin')).to.equal('Inherit');
	});

	it('offers no editing while read-only', async () => {
		await render({ preventCleanup: false });
		element.readonly = true;
		await element.updateComplete;

		expect(!!element.shadowRoot!.querySelector('button')).to.be.false;
	});

	it('keeps every other rule when one rule changes', async () => {
		await render({ preventCleanup: false, keepWithinWeekly: 'P1M', keepYearly: 3, keepAllVersionsNewerThanDays: 7 });

		await choose('keepLast', 'off');

		expect(element.value).to.deep.include({ keepLast: 0, keepWithinWeekly: 'P1M', keepYearly: 3 });
		expect(element.value.keepAllVersionsNewerThanDays).to.be.null;
		expect(element.value.keepLatestVersionPerDayForDays).to.be.null;
	});

	it('starts a custom rule from the inherited value', async () => {
		await render({ preventCleanup: false });

		await choose('keepWithin', 'custom');

		expect(element.value.keepWithin).to.equal('P7D');
	});

	async function inheritLabel(rule: string) {
		if (!select(rule)) await edit(rule);
		return (select(rule) as UUISelectElement).options.find((option) => option.value === 'inherit')?.name;
	}

	function duration(rule: string) {
		return select(rule).parentElement!.querySelector<UmbInputCalendarDurationElement>('umb-input-calendar-duration');
	}

	it('shows the inherited value in the label of the inherit option', async () => {
		await render(
			{ preventCleanup: false },
			{ ...configuration, inherited: { ...configuration.inherited, keepDaily: 0 } },
		);

		expect(await inheritLabel('keepLast')).to.equal('Inherit (4)');
		expect(await inheritLabel('keepDaily')).to.equal('Inherit (Off)');
		expect(await inheritLabel('keepWithin')).to.equal('Inherit (7 days)');
		expect(await inheritLabel('keepWithinHourly')).to.equal('Inherit (Off)');
	});

	it('shows the inherited keep all value in the label of the inherit option', async () => {
		await render({ preventCleanup: false }, { ...configuration, inherited: { keepWeekly: -1 } });

		expect(await inheritLabel('keepWeekly')).to.equal('Inherit (Keep all)');
	});

	it('labels the inherit option without a value while the configuration is not loaded', async () => {
		element = await fixture(
			html`<umb-document-type-history-cleanup .value=${{ preventCleanup: false }}></umb-document-type-history-cleanup>`,
		);

		expect(await inheritLabel('keepLast')).to.equal('Inherit');
		expect(await inheritLabel('keepWithin')).to.equal('Inherit');
	});

	it('treats an inherited negative count other than -1 as off', async () => {
		await render({ preventCleanup: false }, { ...configuration, inherited: { keepLast: -5 } });

		expect(await inheritLabel('keepLast')).to.equal('Inherit (Off)');
	});

	it('treats a saved negative count other than -1 as off', async () => {
		await render({ preventCleanup: false, keepDaily: -5 });

		expect(text('keepDaily')).to.equal('Off');
	});

	it('shows an enforced rule in the summary and leaves only the other rule of its period editable', async () => {
		await render({ preventCleanup: false, keepWithinMonthly: 'P1Y' });

		expect(text('keepWithinMonthly')).to.equal('6 months');
		await edit('keepMonthly');
		expect(!!select('keepMonthly')).to.be.true;
		expect(!!select('keepWithinMonthly')).to.be.false;
	});

	it('offers no editing for a period with both rules enforced', async () => {
		await render({ preventCleanup: false }, { ...configuration, configured: { keepDaily: 0, keepWithinDaily: 'P1Y' } });

		expect(!!button('daily')).to.be.false;
		expect(!!button('weekly')).to.be.true;
		expect(summary('keepDaily').hasAttribute('data-enforced')).to.be.true;
		expect(summary('keepDaily').querySelector('span')!.title).to.equal('Set in configuration');
		expect(summary('keepWeekly').hasAttribute('data-enforced')).to.be.false;
	});

	it('keeps a custom window when its fields pass through zero while editing', async () => {
		await render({ preventCleanup: false, keepWithinDaily: 'P1M' });
		await edit('keepWithinDaily');
		const input = duration('keepWithinDaily')!;
		input.value = 'P0D';
		input.dispatchEvent(new UmbChangeEvent());
		await element.updateComplete;

		expect(element.value.keepWithinDaily).to.equal('P1M');
		expect(select('keepWithinDaily').value).to.equal('custom');
		expect(!!duration('keepWithinDaily')).to.be.true;
	});

	it('stores an edited custom window', async () => {
		await render({ preventCleanup: false, keepWithinDaily: 'P1M' });
		await edit('keepWithinDaily');
		const input = duration('keepWithinDaily')!;
		input.value = 'P2M';
		input.dispatchEvent(new UmbChangeEvent());

		expect(element.value.keepWithinDaily).to.equal('P2M');
	});

	it('keeps the other rules and clears the legacy settings when prevent cleanup changes', async () => {
		await render({
			preventCleanup: false,
			keepLast: 10,
			keepWithinWeekly: 'P1M',
			keepAllVersionsNewerThanDays: 7,
			keepLatestVersionPerDayForDays: 30,
		});
		const toggle = element.shadowRoot!.querySelector<UUIBooleanInputElement>('uui-toggle')!;
		toggle.checked = true;
		const changed = oneEvent(element, 'change');
		toggle.dispatchEvent(new UUIBooleanInputEvent(UUIBooleanInputEvent.CHANGE));
		await changed;

		expect(element.value).to.deep.include({ preventCleanup: true, keepLast: 10, keepWithinWeekly: 'P1M' });
		expect(element.value.keepAllVersionsNewerThanDays).to.be.null;
		expect(element.value.keepLatestVersionPerDayForDays).to.be.null;
	});

	it('shows an enforced prevent cleanup read-only and hides the rules', async () => {
		await render({ preventCleanup: false }, { ...configuration, configured: { preventCleanup: true } });
		await element.updateComplete;

		expect(!!element.shadowRoot!.querySelector('.grid')).to.be.false;
		expect(element.shadowRoot!.querySelector('uui-toggle')!.readonly).to.be.true;
		expect(element.shadowRoot!.querySelector('uui-toggle')!.checked).to.be.true;
		expect(element.shadowRoot!.querySelector('uui-toggle')!.title).to.equal('Set in configuration');
	});

	it('notes that configured rules are not applied while the document type prevents cleanup', async () => {
		const note = () => element.shadowRoot!.querySelector('[data-note="configured-rules-not-applied"]');

		await render({ preventCleanup: true });
		expect(!!note()).to.be.true;

		await render({ preventCleanup: false });
		expect(!!note()).to.be.false;

		await render({ preventCleanup: true }, { ...configuration, configured: {} });
		expect(!!note()).to.be.false;

		await render({ preventCleanup: false }, { ...configuration, configured: { preventCleanup: true, keepDaily: 0 } });
		expect(!!note()).to.be.false;
	});

	it('hides the rules without clearing them while cleanup is prevented', async () => {
		await render({ preventCleanup: true, keepLast: 10 });

		expect(!!element.shadowRoot!.querySelector('.grid')).to.be.false;
		expect(element.value.keepLast).to.equal(10);
	});

	it('shows the note when cleanup is disabled globally', async () => {
		await render({ preventCleanup: false }, { ...configuration, enableCleanup: false });

		expect(!!element.shadowRoot!.querySelector('[data-note="globally-disabled"]')).to.be.true;
	});

	for (const [width, columns] of [
		['36em', 1],
		['50em', 2],
		['70em', 4],
	] as const) {
		it(`aligns the fields with their column and shows a window in ${columns} column(s) at ${width}`, async () => {
			await render({ preventCleanup: false, keepYearly: 1, keepWithinYearly: 'P1D' });
			element.style.width = width;
			await edit('keepYearly');
			const headers = element.shadowRoot!.querySelectorAll('[role="columnheader"]');
			const count = select('keepYearly').getBoundingClientRect();
			const window = select('keepWithinYearly').getBoundingClientRect();
			const input = select('keepYearly').parentElement!.querySelector('uui-input')!.getBoundingClientRect();
			const parts = Array.from(duration('keepWithinYearly')!.shadowRoot!.querySelectorAll('uui-input')).map((part) =>
				part.getBoundingClientRect(),
			);

			expect(count.left).to.be.closeTo(headers[1].getBoundingClientRect().left, 1);
			expect(window.left).to.be.closeTo(headers[2].getBoundingClientRect().left, 1);
			expect(input.width).to.be.closeTo(count.width, 1);
			for (const part of parts) expect(part.width).to.be.closeTo(count.width, 1);
			expect(new Set(parts.map((part) => Math.round(part.left))).size).to.equal(columns);
			expect(Math.min(...parts.map((part) => part.left))).to.be.closeTo(window.left, 1);
			expect(Math.max(...parts.map((part) => part.right))).to.be.closeTo(window.right, 1);
			expect(window.right).to.be.at.most(element.getBoundingClientRect().right + 1);
			expect(element.shadowRoot!.querySelector('.edit')!.getBoundingClientRect().right).to.be.closeTo(
				element.getBoundingClientRect().right,
				1,
			);
		});
	}

	it('keeps the fields within a narrow element', async () => {
		await render({ preventCleanup: false, keepYearly: 1, keepWithinYearly: 'P1D' });
		element.style.width = '22em';
		await edit('keepYearly');
		const headers = element.shadowRoot!.querySelectorAll('[role="columnheader"]');
		const count = select('keepYearly').getBoundingClientRect();
		const window = select('keepWithinYearly').getBoundingClientRect();

		expect(count.left).to.be.closeTo(headers[1].getBoundingClientRect().left, 1);
		expect(window.left).to.be.closeTo(headers[2].getBoundingClientRect().left, 1);
		expect(window.top).to.be.closeTo(count.top, 1);
		expect(window.width).to.be.closeTo(count.width, 1);
		expect(window.right).to.be.at.most(element.getBoundingClientRect().right + 1);
	});
});
