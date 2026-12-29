import type { UmbDocumentTypeCleanupModel } from '../../../../types.js';
import type {
	UmbDocumentTypeCleanupConfigurationModel,
	UmbDocumentTypeCleanupRulesModel,
} from '../../../../configuration/types.js';
import {
	css,
	customElement,
	html,
	ifDefined,
	nothing,
	property,
	ref,
	state,
	when,
} from '@umbraco-cms/backoffice/external/lit';
import { UmbChangeEvent } from '@umbraco-cms/backoffice/event';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { parseCalendarDuration } from '@umbraco-cms/backoffice/utils';
import {
	UMB_VALIDATION_CONTEXT,
	UMB_VALIDATION_EMPTY_LOCALIZATION_KEY,
	umbBindToValidation,
} from '@umbraco-cms/backoffice/validation';
import type { UmbInputCalendarDurationElement } from '@umbraco-cms/backoffice/components';
import type { PropertyValues } from '@umbraco-cms/backoffice/external/lit';
import type {
	UUIBooleanInputEvent,
	UUIInputElement,
	UUISelectElement,
	UUISelectEvent,
} from '@umbraco-cms/backoffice/external/uui';

type UmbCountRule = 'keepLast' | 'keepHourly' | 'keepDaily' | 'keepWeekly' | 'keepMonthly' | 'keepYearly';
type UmbWindowRule =
	| 'keepWithin'
	| 'keepWithinHourly'
	| 'keepWithinDaily'
	| 'keepWithinWeekly'
	| 'keepWithinMonthly'
	| 'keepWithinYearly';
type UmbRuleState = 'inherit' | 'off' | 'all' | 'custom';

interface UmbCleanupPeriod {
	name: string;
	label: string;
	count: UmbCountRule;
	window: UmbWindowRule;
}

const PERIODS: ReadonlyArray<UmbCleanupPeriod> = [
	{
		name: 'everyVersion',
		label: 'contentTypeEditor_historyCleanupPeriodEveryVersion',
		count: 'keepLast',
		window: 'keepWithin',
	},
	{
		name: 'hourly',
		label: 'contentTypeEditor_historyCleanupPeriodHourly',
		count: 'keepHourly',
		window: 'keepWithinHourly',
	},
	{
		name: 'daily',
		label: 'contentTypeEditor_historyCleanupPeriodDaily',
		count: 'keepDaily',
		window: 'keepWithinDaily',
	},
	{
		name: 'weekly',
		label: 'contentTypeEditor_historyCleanupPeriodWeekly',
		count: 'keepWeekly',
		window: 'keepWithinWeekly',
	},
	{
		name: 'monthly',
		label: 'contentTypeEditor_historyCleanupPeriodMonthly',
		count: 'keepMonthly',
		window: 'keepWithinMonthly',
	},
	{
		name: 'yearly',
		label: 'contentTypeEditor_historyCleanupPeriodYearly',
		count: 'keepYearly',
		window: 'keepWithinYearly',
	},
];

const MAX_COUNT = 2147483647;

function countState(value: number | null | undefined): UmbRuleState {
	if (value == null) return 'inherit';
	if (value === -1) return 'all';
	if (value <= 0) return 'off';
	return 'custom';
}

function windowState(value: string | null | undefined): UmbRuleState {
	if (value == null) return 'inherit';
	const duration = parseCalendarDuration(value);
	return duration && !duration.years && !duration.months && !duration.days && !duration.hours ? 'off' : 'custom';
}

/**
 * Edits the history cleanup rules of a document type.
 * @element umb-document-type-history-cleanup
 * @fires change - When a setting changes; `value` then holds every setting, with only the edited one changed.
 */
@customElement('umb-document-type-history-cleanup')
export class UmbDocumentTypeHistoryCleanupElement extends UmbLitElement {
	/**
	 * The saved history cleanup settings of the document type.
	 */
	@property({ attribute: false })
	value: UmbDocumentTypeCleanupModel = { preventCleanup: false };

	/**
	 * The settings that the document type inherits, and the ones that configuration or code lock.
	 */
	@property({ attribute: false })
	configuration?: UmbDocumentTypeCleanupConfigurationModel;

	/**
	 * Makes every setting read-only.
	 */
	@property({ type: Boolean, reflect: true })
	readonly = false;

	@state()
	private _expanded?: string;

	#validationContext?: typeof UMB_VALIDATION_CONTEXT.TYPE;

	constructor() {
		super();
		this.consumeContext(UMB_VALIDATION_CONTEXT, (context) => {
			this.#validationContext = context;
			this.#clearHiddenMessages();
		});
	}

	protected override updated(changedProperties: PropertyValues<this>) {
		super.updated(changedProperties);
		this.#clearHiddenMessages();
	}

	/** A rule without a field shows its last valid value, so a message that its field left behind no longer applies. */
	#clearHiddenMessages() {
		for (const rule of PERIODS.flatMap(({ count, window }) => [count, window])) {
			if (this.shadowRoot?.querySelector(`[data-field="${rule}"]`)) continue;
			this.#validationContext?.messages?.removeMessagesByTypeAndPath('client', `$.cleanup.${rule}`);
		}
	}

	#configured(rule: keyof UmbDocumentTypeCleanupRulesModel) {
		return this.configuration?.configured[rule] ?? null;
	}

	#hasConfiguredRules() {
		return PERIODS.some(({ count, window }) => this.#configured(count) !== null || this.#configured(window) !== null);
	}

	#update(changes: Partial<UmbDocumentTypeCleanupModel>) {
		this.value = {
			...this.value,
			...changes,
			keepAllVersionsNewerThanDays: null,
			keepLatestVersionPerDayForDays: null,
		};
		this.dispatchEvent(new UmbChangeEvent());
	}

	#onCountState(rule: UmbCountRule, event: UUISelectEvent) {
		const state = (event.target as UUISelectElement).value as UmbRuleState;
		const inherited = this.configuration?.inherited[rule];
		const values: Record<UmbRuleState, number | null> = {
			inherit: null,
			off: 0,
			all: -1,
			custom: inherited && inherited > 0 ? inherited : 1,
		};
		this.#update({ [rule]: values[state] });
	}

	#onWindowState(rule: UmbWindowRule, event: UUISelectEvent) {
		const state = (event.target as UUISelectElement).value as UmbRuleState;
		const inherited = this.configuration?.inherited[rule];
		const values: Record<UmbRuleState, string | null> = {
			inherit: null,
			off: 'P0D',
			all: null,
			custom: inherited && windowState(inherited) === 'custom' ? inherited : 'P1D',
		};
		this.#update({ [rule]: values[state] });
	}

	#onCount(rule: UmbCountRule, event: Event) {
		const number = Number((event.target as HTMLInputElement).value);
		if (Number.isInteger(number) && number > 0 && number <= MAX_COUNT) this.#update({ [rule]: number });
	}

	#addCountValidators = (element?: Element) => {
		const input = element as UUIInputElement | undefined;
		input?.addValidator(
			'badInput',
			() => this.localize.term('validation_numberInteger'),
			() => !Number.isInteger(Number(input.value)),
		);
		input?.addValidator(
			'rangeUnderflow',
			() => this.localize.term('validation_numberMinimum', 1),
			() => input.value !== '' && Number(input.value) < 1,
		);
		input?.addValidator(
			'rangeOverflow',
			() => this.localize.term('validation_numberMaximum', MAX_COUNT),
			() => Number(input.value) > MAX_COUNT,
		);
	};

	#onWindow(rule: UmbWindowRule, event: UmbChangeEvent) {
		const value = (event.target as UmbInputCalendarDurationElement).value;
		if (windowState(value) === 'custom') this.#update({ [rule]: value });
	}

	#toggle(period: UmbCleanupPeriod) {
		const invalid = Array.from(
			this.shadowRoot!.querySelectorAll<UUIInputElement | UmbInputCalendarDurationElement>(
				'.edit uui-input, .edit umb-input-calendar-duration',
			),
		).find((input) => !input.checkValidity());
		if (invalid) {
			void invalid.focus();
			return;
		}

		this._expanded = this._expanded === period.name ? undefined : period.name;
	}

	#countLabel(value: number | null | undefined) {
		const state = countState(value);
		if (state === 'off' || state === 'inherit') return this.localize.term('contentTypeEditor_historyCleanupRuleOff');
		if (state === 'all') return this.localize.term('contentTypeEditor_historyCleanupRuleKeepAll');
		return String(value);
	}

	#windowLabel(value: string | null | undefined) {
		if (value == null || windowState(value) === 'off') {
			return this.localize.term('contentTypeEditor_historyCleanupRuleOff');
		}

		const duration = parseCalendarDuration(value);
		if (!duration) return value;

		const parts = (
			[
				[duration.years, 'year'],
				[duration.months, 'month'],
				[duration.days, 'day'],
				[duration.hours, 'hour'],
			] as const
		)
			.filter(([amount]) => amount > 0)
			.map(([amount, unit]) => this.localize.number(amount, { style: 'unit', unit, unitDisplay: 'long' }));
		return new Intl.ListFormat(this.localize.lang(), { type: 'unit' }).format(parts);
	}

	#getOptions(state: UmbRuleState, withKeepAll: boolean, inheritedLabel?: string) {
		const states: Array<[UmbRuleState, string]> = [
			['inherit', 'contentTypeEditor_historyCleanupRuleInherit'],
			['off', 'contentTypeEditor_historyCleanupRuleOff'],
			...(withKeepAll
				? ([['all', 'contentTypeEditor_historyCleanupRuleKeepAll']] as Array<[UmbRuleState, string]>)
				: []),
			['custom', 'contentTypeEditor_historyCleanupRuleCustom'],
		];
		return states.map(([value, key]) => ({
			name: value === 'inherit' ? this.#inheritLabel(inheritedLabel) : this.localize.term(key),
			value,
			selected: value === state,
		}));
	}

	#inheritLabel(inheritedLabel?: string) {
		return inheritedLabel === undefined
			? this.localize.term('contentTypeEditor_historyCleanupRuleInherit')
			: this.localize.term('contentTypeEditor_historyCleanupRuleInheritValue', inheritedLabel);
	}

	#renderSummary(rule: UmbCountRule | UmbWindowRule, inherits: boolean, label: string, notation?: string | null) {
		const enforced = this.#configured(rule) !== null;
		const source = this.localize.term('contentTypeEditor_historyCleanupSetInConfiguration');
		const title = [notation, enforced ? source : undefined].filter(Boolean).join(', ');
		return html`<div role="cell" data-summary=${rule} ?data-enforced=${enforced}>
			<span title=${ifDefined(title || undefined)}>${inherits ? this.#inheritLabel(label) : label}</span>
			${enforced ? html`<span class="visually-hidden">${source}</span>` : nothing}
		</div>`;
	}

	#renderCountSummary(rule: UmbCountRule) {
		const value = (this.#configured(rule) as number | null) ?? this.value[rule];
		const inherits = value == null;
		if (inherits && !this.configuration) return this.#renderSummary(rule, false, this.#inheritLabel());
		return this.#renderSummary(
			rule,
			inherits,
			this.#countLabel(inherits ? this.configuration?.inherited[rule] : value),
		);
	}

	#renderWindowSummary(rule: UmbWindowRule) {
		const value = (this.#configured(rule) as string | null) ?? this.value[rule];
		const inherits = value == null;
		if (inherits && !this.configuration) return this.#renderSummary(rule, false, this.#inheritLabel());
		const effective = inherits ? this.configuration?.inherited[rule] : value;
		const notation = windowState(effective) === 'custom' ? effective : undefined;
		return this.#renderSummary(rule, inherits, this.#windowLabel(effective), notation);
	}

	#renderCount(rule: UmbCountRule, label: string) {
		if (this.#configured(rule) !== null) return nothing;
		const value = this.value[rule];
		const state = countState(value);
		return html`
			<uui-select
				data-rule=${rule}
				label=${label}
				.options=${this.#getOptions(
					state,
					true,
					this.configuration ? this.#countLabel(this.configuration.inherited[rule]) : undefined,
				)}
				@change=${(event: UUISelectEvent) => this.#onCountState(rule, event)}></uui-select>
			${state === 'custom'
				? html`<umb-form-validation-message>
						<uui-input
							type="number"
							min="1"
							max=${MAX_COUNT}
							step="1"
							required
							.requiredMessage=${UMB_VALIDATION_EMPTY_LOCALIZATION_KEY}
							data-field=${rule}
							label=${label}
							.value=${String(value)}
							@change=${(event: Event) => this.#onCount(rule, event)}
							${ref(this.#addCountValidators)}
							${umbBindToValidation(this, `$.cleanup.${rule}`, value)}></uui-input>
					</umb-form-validation-message>`
				: nothing}
		`;
	}

	#renderWindow(rule: UmbWindowRule, label: string) {
		if (this.#configured(rule) !== null) return nothing;
		const value = this.value[rule];
		const state = windowState(value);
		return html`<div class="window">
			<uui-select
				data-rule=${rule}
				label=${label}
				.options=${this.#getOptions(
					state,
					false,
					this.configuration ? this.#windowLabel(this.configuration.inherited[rule]) : undefined,
				)}
				@change=${(event: UUISelectEvent) => this.#onWindowState(rule, event)}></uui-select>
			${state === 'custom'
				? html`<umb-form-validation-message>
						<umb-input-calendar-duration
							required
							positive
							data-field=${rule}
							label=${label}
							.value=${value ?? undefined}
							@change=${(event: UmbChangeEvent) => this.#onWindow(rule, event)}
							${umbBindToValidation(this, `$.cleanup.${rule}`, value)}></umb-input-calendar-duration>
					</umb-form-validation-message>`
				: nothing}
		</div>`;
	}

	#renderPeriod(period: UmbCleanupPeriod) {
		const label = this.localize.term(period.label);
		const editable =
			!this.readonly && (this.#configured(period.count) === null || this.#configured(period.window) === null);
		const expanded = editable && this._expanded === period.name;
		return html`
			<div role="row">
				<span role="rowheader">
					${editable
						? html`<button
								type="button"
								data-period=${period.name}
								aria-expanded=${expanded}
								@click=${() => this.#toggle(period)}>
								<uui-symbol-expand .open=${expanded}></uui-symbol-expand>
								${label}
							</button>`
						: html`<span class="locked">${label}</span>`}
				</span>
				${this.#renderCountSummary(period.count)} ${this.#renderWindowSummary(period.window)}
			</div>
			${expanded
				? html`<div role="row" class="edit">
						<div role="cell"></div>
						<div role="cell">
							${this.#renderCount(
								period.count,
								`${label}: ${this.localize.term('contentTypeEditor_historyCleanupKeepNewest')}`,
							)}
						</div>
						<div role="cell">
							${this.#renderWindow(
								period.window,
								`${label}: ${this.localize.term('contentTypeEditor_historyCleanupKeepWithin')}`,
							)}
						</div>
					</div>`
				: nothing}
		`;
	}

	override render() {
		const configuredPrevent = this.configuration?.configured.preventCleanup ?? null;
		const preventCleanup = configuredPrevent ?? this.value.preventCleanup;
		const enforced = configuredPrevent !== null;
		const source = this.localize.term('contentTypeEditor_historyCleanupSetInConfiguration');
		return html`
			<div>
				<uui-toggle
					label=${this.localize.term('contentTypeEditor_historyCleanupPreventCleanup')}
					title=${ifDefined(enforced ? source : undefined)}
					?data-enforced=${enforced}
					.checked=${preventCleanup}
					?readonly=${this.readonly || enforced}
					@change=${(event: UUIBooleanInputEvent) => {
						this.#update({ preventCleanup: event.target.checked });
					}}></uui-toggle>
				${enforced ? html`<span class="visually-hidden">${source}</span>` : nothing}
			</div>
			${preventCleanup && !enforced && this.#hasConfiguredRules()
				? html`<p data-note="configured-rules-not-applied">
						<umb-localize key="contentTypeEditor_historyCleanupConfiguredRulesNotApplied"></umb-localize>
					</p>`
				: nothing}
			${when(
				!preventCleanup,
				() => html`
					${this.configuration && !this.configuration.enableCleanup
						? html`<p data-note="globally-disabled">
								<umb-localize key="contentTypeEditor_historyCleanupGloballyDisabled"></umb-localize>
							</p>`
						: nothing}
					<p><umb-localize key="contentTypeEditor_historyCleanupRulesDescription"></umb-localize></p>
					<div class="grid" role="table">
						<div role="row" class="header">
							<span role="columnheader">${this.localize.term('contentTypeEditor_historyCleanupPeriod')}</span>
							<span role="columnheader">${this.localize.term('contentTypeEditor_historyCleanupKeepNewest')}</span>
							<span role="columnheader">${this.localize.term('contentTypeEditor_historyCleanupKeepWithin')}</span>
						</div>
						${PERIODS.map((period) => this.#renderPeriod(period))}
					</div>
				`,
			)}
		`;
	}

	static override styles = css`
		:host {
			display: block;
			container: history-cleanup / inline-size;
		}
		.grid {
			margin-inline-start: calc(var(--uui-size-space-4) * -1);
		}
		.grid [role='row'] {
			display: grid;
			grid-template-columns: minmax(8em, 10em) 12em minmax(10em, 1fr);
			gap: var(--uui-size-space-4);
			align-items: center;
			min-height: var(--uui-size-14);
			padding: var(--uui-size-space-1) var(--uui-size-space-4);
			box-sizing: border-box;
		}
		.grid [role='row']:not(.header, .edit) {
			border-top: 1px solid var(--uui-color-divider);
		}
		.grid .header,
		.grid [role='rowheader'] {
			font-weight: bold;
		}
		.grid .edit {
			align-items: start;
			padding-block: var(--uui-size-space-4);
			background-color: var(--uui-color-surface-alt);
		}
		.edit [role='cell'] {
			display: flex;
			flex-direction: column;
			gap: var(--uui-size-space-2);
		}
		.edit [role='cell']:last-child {
			container-type: inline-size;
		}
		[data-enforced] {
			opacity: 0.7;
		}
		[title] {
			cursor: help;
		}
		[data-summary] [title] {
			text-decoration: underline dotted;
			text-underline-offset: 0.2em;
		}
		.visually-hidden {
			position: absolute;
			width: 1px;
			height: 1px;
			overflow: hidden;
			clip-path: inset(50%);
			white-space: nowrap;
		}
		button {
			display: flex;
			align-items: center;
			gap: var(--uui-size-space-2);
			margin-inline-start: calc(var(--uui-size-space-2) * -1);
			padding: var(--uui-size-space-2);
			border: none;
			background: none;
			color: inherit;
			font: inherit;
			text-align: start;
			cursor: pointer;
		}
		button:hover {
			color: var(--uui-color-interactive-emphasis);
		}
		.locked {
			padding-inline-start: calc(var(--uui-size-4) + var(--uui-size-space-2));
		}
		.window {
			display: flex;
			flex-direction: column;
			gap: var(--uui-size-space-2);
			width: 10em;
		}
		@container (min-width: 21em) {
			.window {
				width: calc(20em + var(--uui-size-space-2));
			}
		}
		@container (min-width: 42em) {
			.window {
				width: calc(40em + 3 * var(--uui-size-space-2));
			}
		}
		umb-form-validation-message {
			display: block;
		}
		umb-form-validation-message > uui-input {
			display: flex;
		}
		umb-form-validation-message > :invalid:not([pristine]) {
			margin-block-end: var(--uui-size-space-2);
		}
		.edit [role='cell'] > uui-select,
		.edit [role='cell'] > umb-form-validation-message {
			width: 10em;
		}
		uui-input,
		.window uui-select,
		.window umb-input-calendar-duration {
			width: 100%;
		}
		@container history-cleanup (max-width: 34em) {
			.grid [role='row'] {
				grid-template-columns: repeat(2, minmax(0, 1fr));
			}
			.grid [role='row'] > :first-child {
				grid-column: 1 / -1;
			}
			.grid .edit > :first-child {
				display: none;
			}
			.edit [role='cell'] > uui-select,
			.edit [role='cell'] > umb-form-validation-message,
			.window {
				width: 100%;
			}
		}
	`;
}

export default UmbDocumentTypeHistoryCleanupElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-document-type-history-cleanup': UmbDocumentTypeHistoryCleanupElement;
	}
}
