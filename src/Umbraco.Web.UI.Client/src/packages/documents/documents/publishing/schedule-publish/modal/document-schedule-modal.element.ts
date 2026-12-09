import { UmbDocumentVariantState } from '../../../variant-state.js';
import type { UmbDocumentVariantOptionModel } from '../../../types.js';
import { isNotPublishedMandatory } from '../../utils.js';
import { UmbDocumentVariantLanguagePickerElement } from '../../../modals/index.js';
import { mirrorSchedule } from './mirror-schedules.function.js';
import type {
	UmbDocumentScheduleModalData,
	UmbDocumentScheduleModalValue,
	UmbDocumentScheduleSelectionModel,
} from './document-schedule-modal.token.js';
import { css, customElement, html, ref, repeat, state, when } from '@umbraco-cms/backoffice/external/lit';
import { UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import { UmbSelectionManager } from '@umbraco-cms/backoffice/utils';
import { umbBindToValidation, UmbValidationContext } from '@umbraco-cms/backoffice/validation';
import type { UmbEntityReferencesConfig } from '@umbraco-cms/backoffice/relations';
import type { UmbInputDateElement } from '@umbraco-cms/backoffice/components';
import type { UUIBooleanInputElement, UUIButtonState } from '@umbraco-cms/backoffice/external/uui';

import '@umbraco-cms/backoffice/relations';

@customElement('umb-document-schedule-modal')
export class UmbDocumentScheduleModalElement extends UmbModalBaseElement<
	UmbDocumentScheduleModalData,
	UmbDocumentScheduleModalValue
> {
	#selectionManager = new UmbSelectionManager<string>(this);

	@state()
	private _options: Array<UmbDocumentVariantOptionModel> = [];

	@state()
	private _hasNotSelectedMandatory?: boolean;

	@state()
	private readonly _selection: Array<UmbDocumentScheduleSelectionModel> = [];

	@state()
	private _isAllSelected = false;

	@state()
	private _scheduleForAll = false;

	@state()
	private _internalValues: Array<UmbDocumentScheduleSelectionModel> = [];

	@state()
	private _submitButtonState?: UUIButtonState;

	@state()
	private _referencesConfig?: UmbEntityReferencesConfig;

	#validation = new UmbValidationContext(this);

	#pickableFilter = (option: UmbDocumentVariantOptionModel) => {
		if (isNotPublishedMandatory(option)) {
			return true;
		}
		if (!option.variant || option.variant.state === UmbDocumentVariantState.NOT_CREATED) {
			// If no data present, then its not pickable.
			return false;
		}
		return this.data?.pickableFilter ? this.data.pickableFilter(option) : true;
	};

	constructor() {
		super();
		this.observe(
			this.#selectionManager.selection,
			(selection) => {
				if (!this._options && !selection) return;

				// New selections are mapped to the schedule data
				this._selection.length = 0;
				for (const unique of selection) {
					const existing = this._internalValues.find((s) => s.unique === unique);
					if (existing) {
						this._selection.push(existing);
					}
				}
				this._isAllSelected = this.#isAllSelected();

				if (this._scheduleForAll && !this.#isSourceSelected()) {
					this._scheduleForAll = false;
				}

				//Getting not published mandatory options — the options that are mandatory and not currently published.
				const missingMandatoryOptions = this._options.filter(isNotPublishedMandatory);
				this._hasNotSelectedMandatory = missingMandatoryOptions.some((option) => !selection.includes(option.unique));

				this.requestUpdate();
			},
			null,
		);
	}

	override firstUpdated() {
		this._internalValues = this.data?.prevalues ? [...this.data.prevalues] : [];
		this.#configureSelectionManager();
		this.#configureReferences();
	}

	#configureReferences() {
		if (!this.data) return;
		const { unique, itemRepositoryAlias, referenceRepositoryAlias } = this.data;
		if (!unique) return;
		if (!itemRepositoryAlias) return;
		if (!referenceRepositoryAlias) return;

		this._referencesConfig = { unique, itemRepositoryAlias, referenceRepositoryAlias };
	}

	async #configureSelectionManager() {
		this.#selectionManager.setMultiple(true);
		this.#selectionManager.setSelectable(true);

		this.#selectionManager.setAllowLimitation((unique) => {
			const option = this._options.find((o) => o.unique === unique);
			return option ? this.#pickableFilter(option) : true;
		});

		// Only display variants that are relevant to pick from, i.e. variants that are draft, not-published-mandatory or published with pending changes.
		// If we don't know the state (e.g. from a bulk publishing selection) we need to consider it available for selection.
		this._options =
			this.data?.options.filter(
				(option) =>
					(option.variant && option.variant.state === null) ||
					isNotPublishedMandatory(option) ||
					option.variant?.state !== UmbDocumentVariantState.NOT_CREATED,
			) ?? [];

		let selected = this.data?.activeVariants ?? [];

		// Only display variants that are relevant to pick from, i.e. variants that are draft, not-published-mandatory or published with pending changes.
		// If we don't know the state (e.g. from a bulk publishing selection) we need to consider it available for selection.
		const validOptions = this._options.filter((option) => this.#pickableFilter(option));

		// Filter selection based on options:
		selected = selected.filter((unique) => validOptions.some((o) => o.unique === unique));

		this.#selectionManager.setSelection(selected);
	}

	async #submit() {
		this._submitButtonState = 'waiting';
		try {
			await this.#validation.validate();
			this._submitButtonState = 'success';
			const source = this.#sourceUnique();
			this.value = {
				selection: this._scheduleForAll && source ? mirrorSchedule(this._selection, source) : this._selection,
			};
			this.modalContext?.submit();
		} catch {
			this._submitButtonState = 'failed';
		} finally {
			this._submitButtonState = undefined;
		}
	}

	#close() {
		this.modalContext?.reject();
	}

	#isSelected(unique: string) {
		return this._selection.some((s) => s.unique === unique);
	}

	#hasSelectableOption() {
		const isAllowed = this.#selectionManager.getAllowLimitation();
		return this._options.some((option) => isAllowed(option.unique));
	}

	#onSelectAllChange(event: Event) {
		const allUniques = this._options.map((o) => o.unique);
		const filter = this.#selectionManager.getAllowLimitation();
		const allowedUniques = allUniques.filter((unique) => filter(unique));

		if ((event.target as UUIBooleanInputElement).checked) {
			this.#selectionManager.setSelection(allowedUniques);
		} else {
			this.#selectionManager.setSelection([]);
		}
	}

	#isAllSelected() {
		const allUniques = this._options.map((o) => o.unique);
		const filter = this.#selectionManager.getAllowLimitation();
		const allowedUniques = allUniques.filter((unique) => filter(unique));
		return this._selection.length !== 0 && this._selection.length === allowedUniques.length;
	}

	#sourceUnique(): string | undefined {
		return this.data?.currentVariant;
	}

	#isSourceSelected(): boolean {
		const source = this.#sourceUnique();
		return !!source && this.#isSelected(source);
	}

	#isMirrored(unique: string): boolean {
		return this._scheduleForAll && unique !== this.#sourceUnique() && this.#isSelected(unique);
	}

	async #onScheduleForAllChange(event: Event) {
		this._scheduleForAll = (event.target as UUIBooleanInputElement).checked;
		await this.updateComplete;
		await this.#validation.validate().catch(() => undefined);
	}

	override render() {
		return html`<uui-dialog-layout headline=${this.localize.term('content_saveAndScheduleModalTitle')}>
			${when(
				this.data?.ancestorPublishCoverage?.isPathPublished === false,
				() =>
					html`<p class="ancestor-not-published">
						<umb-localize key="content_ancestorNotPublishedScheduleWarning"></umb-localize>
					</p>`,
			)}
			${this.#renderOptions()}
			${when(
				this._referencesConfig,
				() =>
					html`<umb-entity-references-summary
						.config=${this._referencesConfig}
						.entitiesNeedingAttention=${this.data
							?.entitiesNeedingAttention}></umb-entity-references-summary>`,
			)}

			<div slot="actions">
				<uui-button label=${this.localize.term('general_close')} @click=${this.#close}></uui-button>
				<uui-button
					.state=${this._submitButtonState}
					label="${this.localize.term('buttons_schedulePublish')}"
					look="primary"
					color="positive"
					?disabled=${!this._selection.length || this._hasNotSelectedMandatory}
					@click=${this.#submit}></uui-button>
			</div>
		</uui-dialog-layout> `;
	}

	#renderOptions() {
		return html`
			${when(
				this._options.length > 1,
				() => html`
					<div class="options-header">
						<uui-checkbox
							@change=${this.#onSelectAllChange}
							label=${this.localize.term('general_selectAll')}
							.checked=${this._isAllSelected}
							?disabled=${!this.#hasSelectableOption()}></uui-checkbox>
						<uui-checkbox
							@change=${this.#onScheduleForAllChange}
							label=${this.localize.term('content_scheduleForAllLanguages')}
							?disabled=${!this.#isSourceSelected()}
							.checked=${this._scheduleForAll}></uui-checkbox>
					</div>
				`,
			)}
			${repeat(
				this._options,
				(option) => option.unique,
				(option) => this.#renderItem(option),
			)}
		`;
	}

	#renderItem(option: UmbDocumentVariantOptionModel) {
		const pickable = this.#pickableFilter(option);
		const fromDate = this.#fromDate(option.unique);
		const toDate = this.#toDate(option.unique);
		const persistedFromDate = option.variant?.scheduledPublishDate ?? null;
		const persistedToDate = option.variant?.scheduledUnpublishDate ?? null;
		const isChanged = fromDate !== persistedFromDate || toDate !== persistedToDate;

		const mirrored = this.#isMirrored(option.unique);

		return html`
			<uui-menu-item
				?selectable=${pickable}
				?disabled=${!pickable}
				label=${option.variant?.name ?? option.language.name}
				@selected=${() => this.#selectionManager.select(option.unique)}
				@deselected=${() => this.#selectionManager.deselect(option.unique)}
				?selected=${this.#isSelected(option.unique)}>
				<uui-icon slot="icon" name="icon-globe"></uui-icon>
				${UmbDocumentVariantLanguagePickerElement.renderLabel(option)}
			</uui-menu-item>
			${when(
				this.#isSelected(option.unique),
				() => html`
					${when(
						this.#isCultureNotPublishedInAncestors(option),
						() =>
							html`<p class="ancestor-culture-not-published">
								<umb-localize key="content_ancestorCultureNotPublishedScheduleWarning"></umb-localize>
							</p>`,
					)}
					${this.#renderPublishDateInput(option, fromDate, toDate, mirrored)}
				`,
			)}
			${when(
				isChanged,
				() =>
					html`<p>
						${this.localize.term('content_scheduledPendingChanges', this.localize.term('buttons_schedulePublish'))}
					</p>`,
			)}
		`;
	}

	#isCultureNotPublishedInAncestors(option: UmbDocumentVariantOptionModel): boolean {
		const coverage = this.data?.ancestorPublishCoverage;
		if (!coverage?.isPathPublished || !option.culture || !coverage.publishedCultures) return false;
		return !coverage.publishedCultures.includes(option.culture);
	}

	#attachValidatorsToPublish(element: UmbInputDateElement | null) {
		if (!element) return;

		element.addValidator(
			'badInput',
			() => this.localize.term('speechBubbles_scheduleErrReleaseDate1'),
			() => {
				const value = element.value.toString();
				if (!value) return false;
				const date = new Date(value);
				return date < new Date();
			},
		);
	}

	#attachValidatorsToUnpublish(element: UmbInputDateElement | null, unique: string) {
		if (!element) return;

		element.addValidator(
			'badInput',
			() => this.localize.term('speechBubbles_scheduleErrExpireDate1'),
			() => {
				const value = element.value.toString();
				if (!value) return false;
				const date = new Date(value);
				return date < new Date();
			},
		);

		element.addValidator(
			'customError',
			() => this.localize.term('speechBubbles_scheduleErrExpireDate2'),
			() => {
				const value = element.value.toString();
				if (!value) return false;

				// Check if the unpublish date is before the publish date
				const publishTime = this.#fromDate(unique);
				if (!publishTime) return false;

				const date = new Date(value);
				const publishDate = new Date(publishTime);
				return date < publishDate;
			},
		);
	}

	#renderPublishDateInput(
		option: UmbDocumentVariantOptionModel,
		fromDate: string | null,
		toDate: string | null,
		mirrored: boolean,
	) {
		return html`
			<div class="publish-date">
				<uui-form-layout-item>
					<uui-label slot="label"><umb-localize key="content_releaseDate">Publish at</umb-localize></uui-label>
					<div>
						<umb-input-date
							${ref((e) => (mirrored ? undefined : this.#attachValidatorsToPublish(e as UmbInputDateElement)))}
							${umbBindToValidation(this)}
							type="datetime-local"
							?disabled=${mirrored}
							.value=${this.#formatDate(fromDate)}
							@change=${(e: Event) => this.#onFromDateChange(e, option.unique)}
							label=${this.localize.term('content_releaseDate')}>
							<div slot="append">
								${when(
									fromDate && !mirrored,
									() => html`
										<uui-button
											compact
											label=${this.localize.term('general_clear')}
											title=${this.localize.term('general_clear')}
											@click=${() => this.#removeFromDate(option.unique)}>
											<uui-icon name="remove"></uui-icon>
										</uui-button>
									`,
								)}
							</div>
						</umb-input-date>
					</div>
				</uui-form-layout-item>

				<uui-form-layout-item>
					<uui-label slot="label"><umb-localize key="content_unpublishDate">Unpublish at</umb-localize></uui-label>
					<div>
						<umb-input-date
							${ref((e) =>
								mirrored ? undefined : this.#attachValidatorsToUnpublish(e as UmbInputDateElement, option.unique),
							)}
							${umbBindToValidation(this)}
							type="datetime-local"
							?disabled=${mirrored}
							.value=${this.#formatDate(toDate)}
							@change=${(e: Event) => this.#onToDateChange(e, option.unique)}
							label=${this.localize.term('content_unpublishDate')}>
							<div slot="append">
								${when(
									toDate && !mirrored,
									() => html`
										<uui-button
											compact
											label=${this.localize.term('general_clear')}
											title=${this.localize.term('general_clear')}
											@click=${() => this.#removeToDate(option.unique)}>
											<uui-icon name="remove"></uui-icon>
										</uui-button>
									`,
								)}
							</div>
						</umb-input-date>
					</div>
				</uui-form-layout-item>
			</div>
		`;
	}

	// Mirrored variants display the source variant's dates without overwriting their own, so switching
	// "schedule for all" off again restores each variant's schedule.
	#scheduleOf(unique: string) {
		const effective = this.#isMirrored(unique) ? this.#sourceUnique() : unique;
		return this._internalValues.find((s) => s.unique === effective)?.schedule;
	}

	#fromDate(unique: string): string | null {
		return this.#scheduleOf(unique)?.publishTime ?? null;
	}

	#toDate(unique: string): string | null {
		return this.#scheduleOf(unique)?.unpublishTime ?? null;
	}

	#removeFromDate(unique: string): void {
		const variant = this._internalValues.find((s) => s.unique === unique);
		if (!variant) return;
		variant.schedule = {
			...variant.schedule,
			publishTime: null,
		};
		this.#validation.validate();
		this.requestUpdate('_internalValues');
	}

	#removeToDate(unique: string): void {
		const variant = this._internalValues.find((s) => s.unique === unique);
		if (!variant) return;
		variant.schedule = {
			...variant.schedule,
			unpublishTime: null,
		};
		this.#validation.validate();
		this.requestUpdate('_internalValues');
	}

	/**
	 * Formats the date to be compatible with the input type datetime-local
	 * @param {string} dateStr The date to format, example: 2021-01-01T12:00:00.000+01:00
	 * @returns {string | undefined} The formatted date in local time with no offset, example: 2021-01-01T11:00
	 */
	#formatDate(dateStr: string | null): string {
		if (!dateStr) return '';

		const d = new Date(dateStr);

		if (isNaN(d.getTime())) {
			console.warn('[Schedule]: Invalid date:', dateStr);
			return '';
		}

		// We need to subtract the offset to get the correct time in the input field
		// the input field expects local time without offset and the Date object will convert the date to local time
		return (
			d.getFullYear() +
			'-' +
			String(d.getMonth() + 1).padStart(2, '0') +
			'-' +
			String(d.getDate()).padStart(2, '0') +
			'T' +
			String(d.getHours()).padStart(2, '0') +
			':' +
			String(d.getMinutes()).padStart(2, '0')
		);
	}

	#onFromDateChange(e: Event, unique: string) {
		const variant = this._internalValues.find((s) => s.unique === unique);
		if (!variant) return;
		variant.schedule = {
			...variant.schedule,
			publishTime: this.#getDateValue(e),
		};
		this.#validation.validate();
		this.requestUpdate('_internalValues');
	}

	#onToDateChange(e: Event, unique: string) {
		const variant = this._internalValues.find((s) => s.unique === unique);
		if (!variant) return;
		variant.schedule = {
			...variant.schedule,
			unpublishTime: this.#getDateValue(e),
		};
		this.#validation.validate();
		this.requestUpdate('_internalValues');
	}

	#getDateValue(e: Event): string | null {
		const value = (e.target as UmbInputDateElement).value.toString();
		return value.length ? value : null;
	}

	static override readonly styles = [
		UmbTextStyles,
		css`
			:host {
				display: block;
				min-width: 600px;
				max-width: 90vw;
			}

			.label {
				padding: 0.5rem 0;
			}
			.label-status {
				font-size: 0.8rem;
			}

			.publish-date {
				display: flex;
				flex-direction: row;
				justify-content: space-between;
				gap: 1rem;
				border-top: 1px solid var(--uui-color-border);
				border-bottom: 1px solid var(--uui-color-border);
				margin-top: var(--uui-size-space-4);
			}

			.publish-date > uui-form-layout-item {
				flex: 1;
				margin: 0;
				padding: 0.5rem 0 1rem;
			}

			.publish-date > uui-form-layout-item:first-child {
				border-inline-end: 1px dashed var(--uui-color-border);
			}

			.options-header {
				display: flex;
				flex-direction: row;
				flex-wrap: wrap;
				align-items: center;
				gap: var(--uui-size-space-5);
			}

			uui-checkbox {
				margin-bottom: var(--uui-size-space-3);
			}

			uui-menu-item {
				--uui-menu-item-flat-structure: 1;
			}

			.ancestor-not-published {
				margin-top: 0;
			}

			.ancestor-culture-not-published {
				margin: 0;
				font-size: var(--uui-type-small-size);
				color: var(--uui-color-text-alt);
			}
		`,
	];
}

export default UmbDocumentScheduleModalElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-document-schedule-modal': UmbDocumentScheduleModalElement;
	}
}
