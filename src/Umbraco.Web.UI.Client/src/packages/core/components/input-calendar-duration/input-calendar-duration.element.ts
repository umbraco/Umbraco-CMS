import { css, customElement, html, ifDefined, property, state } from '@umbraco-cms/backoffice/external/lit';
import type { UUIInputElement } from '@umbraco-cms/backoffice/external/uui';
import { UmbChangeEvent } from '@umbraco-cms/backoffice/event';
import { UMB_VALIDATION_EMPTY_LOCALIZATION_KEY, UmbFormControlMixin } from '@umbraco-cms/backoffice/validation';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { formatCalendarDuration, parseCalendarDuration, type UmbCalendarDuration } from '@umbraco-cms/backoffice/utils';

type UmbCalendarDurationPart = keyof UmbCalendarDuration;
const PARTS: ReadonlyArray<UmbCalendarDurationPart> = ['years', 'months', 'days', 'hours'];
const MAX_PART = 2147483647;

/**
 * An input for a calendar duration of years, months, days and hours. Its value is an ISO 8601 duration such as `P1Y6M`,
 * or `undefined` while every field is empty or any field is invalid; an empty field counts as zero. An invalid field keeps
 * the text that was typed.
 * @element umb-input-calendar-duration
 * @fires change - When a part changes.
 */
@customElement('umb-input-calendar-duration')
export class UmbInputCalendarDurationElement extends UmbFormControlMixin(UmbLitElement) {
	@state()
	private _parts: Partial<Record<UmbCalendarDurationPart, string>> = {};

	/**
	 * The accessible name of the group of fields.
	 */
	@property({ type: String })
	label?: string;

	/**
	 * Makes every field read-only.
	 */
	@property({ type: Boolean, reflect: true })
	readonly = false;

	/**
	 * Makes the input invalid while every field is empty.
	 */
	@property({ type: Boolean })
	required = false;

	/**
	 * Makes the input invalid while the duration is zero.
	 */
	@property({ type: Boolean })
	positive = false;

	/**
	 * The message shown when the input is required and empty.
	 */
	@property({ type: String })
	requiredMessage = UMB_VALIDATION_EMPTY_LOCALIZATION_KEY;

	/**
	 * The ISO 8601 duration, or `undefined` while every field is empty or any field is invalid.
	 */
	@property()
	public override set value(value: string | undefined) {
		if (value === this.value) return;
		const duration = value ? parseCalendarDuration(value) : undefined;
		if (!duration) {
			this._parts = {};
			return;
		}

		const parts: Partial<Record<UmbCalendarDurationPart, string>> = {};
		PARTS.filter((part) => duration[part] !== 0).forEach((part) => (parts[part] = duration[part].toString()));
		this._parts = Object.keys(parts).length ? parts : { days: '0' };
	}
	public override get value(): string | undefined {
		if (this.#hasInvalidPart() || PARTS.every((part) => !this._parts[part])) return undefined;
		return formatCalendarDuration({
			years: Number(this._parts.years ?? 0),
			months: Number(this._parts.months ?? 0),
			days: Number(this._parts.days ?? 0),
			hours: Number(this._parts.hours ?? 0),
		});
	}

	constructor() {
		super();
		this.addValidator(
			'valueMissing',
			() => this.requiredMessage,
			() => this.required && !this.#hasInvalidPart() && this.value === undefined,
		);
		this.addValidator(
			'badInput',
			() => this.localize.term('validation_numberInteger'),
			() => this.#hasPart((number) => !Number.isInteger(number)),
		);
		this.addValidator(
			'rangeUnderflow',
			() => this.localize.term('validation_numberMinimum', 0),
			() => this.#hasPart((number) => number < 0),
		);
		this.addValidator(
			'rangeOverflow',
			() => this.localize.term('validation_numberMaximum', MAX_PART),
			() => this.#hasPart((number) => number > MAX_PART),
		);
		this.addValidator(
			'customError',
			() => this.localize.term('calendarDuration_positive'),
			() => this.positive && this.value !== undefined && !this.#hasPart((number) => number > 0),
		);
	}

	#hasPart(predicate: (number: number) => boolean) {
		return PARTS.some((part) => !!this._parts[part] && predicate(Number(this._parts[part])));
	}

	#hasInvalidPart() {
		return this.#hasPart((number) => !Number.isInteger(number) || number < 0 || number > MAX_PART);
	}

	override firstUpdated() {
		this.shadowRoot
			?.querySelectorAll<UUIInputElement>('uui-input')
			.forEach((input) => this.addFormControlElement(input));
	}

	override focus() {
		void this.shadowRoot?.querySelector<UUIInputElement>('uui-input')?.focus();
	}

	#onInput(part: UmbCalendarDurationPart, event: InputEvent & { target: HTMLInputElement }) {
		this._parts = { ...this._parts, [part]: event.target.value };
		this.dispatchEvent(new UmbChangeEvent());
	}

	override render() {
		return html`<div class="parts" role="group" aria-label=${ifDefined(this.label)}>
			${PARTS.map((part) => {
				const label = this.localize.term(`calendarDuration_${part}`);
				return html`<div class="part">
					<uui-input
						type="number"
						min="0"
						max=${MAX_PART}
						step="1"
						label=${label}
						.value=${this._parts[part] ?? ''}
						?readonly=${this.readonly}
						@input=${(event: InputEvent & { target: HTMLInputElement }) => this.#onInput(part, event)}></uui-input>
					<span class="unit" aria-hidden="true">${label}</span>
				</div>`;
			})}
		</div>`;
	}

	static override styles = css`
		:host {
			display: block;
			container-type: inline-size;
		}
		.parts {
			display: grid;
			grid-template-columns: minmax(0, 1fr);
			gap: var(--uui-size-space-2);
		}
		@container (min-width: 18em) {
			.parts {
				grid-template-columns: repeat(2, minmax(0, 1fr));
			}
		}
		@container (min-width: 36em) {
			.parts {
				grid-template-columns: repeat(4, minmax(0, 1fr));
			}
		}
		.part {
			position: relative;
			display: flex;
		}
		uui-input {
			width: 100%;
			--uui-input-padding: 1px 5em 1px var(--uui-size-3);
		}
		.unit {
			position: absolute;
			inset: 0 var(--uui-size-3) 0 auto;
			display: flex;
			align-items: center;
			pointer-events: none;
			color: var(--uui-color-text-alt);
			white-space: nowrap;
		}
		:host(:invalid:not([pristine])) uui-input {
			border-color: var(--uui-color-invalid);
		}
	`;
}

export default UmbInputCalendarDurationElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-input-calendar-duration': UmbInputCalendarDurationElement;
	}
}
