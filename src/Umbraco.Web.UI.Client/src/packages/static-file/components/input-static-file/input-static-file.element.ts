import type { UmbStaticFileItemModel } from '../../repository/item/types.js';
import { UmbStaticFilePickerInputContext } from './input-static-file.context.js';
import { css, customElement, html, nothing, property, repeat, state } from '@umbraco-cms/backoffice/external/lit';
import { splitStringToArray, UmbDeprecation } from '@umbraco-cms/backoffice/utils';
import { UmbChangeEvent } from '@umbraco-cms/backoffice/event';
import { isAboveZeroAndBelowMinimum, UmbFormControlMixin } from '@umbraco-cms/backoffice/validation';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UmbServerFilePathUniqueSerializer } from '@umbraco-cms/backoffice/server-file-system';
import { UmbSorterController } from '@umbraco-cms/backoffice/sorter';
import type { UmbRepositoryItemsStatus } from '@umbraco-cms/backoffice/repository';

import '@umbraco-cms/backoffice/entity-item';

@customElement('umb-input-static-file')
export class UmbInputStaticFileElement extends UmbFormControlMixin<string | undefined, typeof UmbLitElement>(
	UmbLitElement,
) {
	#serializer = new UmbServerFilePathUniqueSerializer();

	#sorter = new UmbSorterController<string>(this, {
		getUniqueOfElement: (element) => {
			return element.id;
		},
		getUniqueOfModel: (modelEntry) => {
			return modelEntry;
		},
		identifier: 'Umb.SorterIdentifier.InputStaticFile',
		itemSelector: 'umb-entity-item-ref',
		disabledItemSelector: '[error]',
		containerSelector: 'uui-ref-list',
		onChange: ({ model }) => {
			this.selection = model;
			this.dispatchEvent(new UmbChangeEvent());
		},
	});

	/**
	 * This is a minimum amount of selected files in this input.
	 * @type {number}
	 * @attr
	 * @default
	 */
	@property({ type: Number })
	public set min(value: number) {
		this.#pickerContext.min = value;
	}
	public get min(): number {
		return this.#pickerContext.min;
	}

	/**
	 * Min validation message. When not set, a localized message stating the minimum and how many more items are needed is used.
	 * @type {string}
	 * @attr
	 * @default undefined
	 */
	@property({ type: String, attribute: 'min-message' })
	minMessage?: string;

	/**
	 * This is a maximum amount of selected files in this input.
	 * @type {number}
	 * @attr
	 * @default
	 */
	@property({ type: Number })
	public set max(value: number) {
		this.#pickerContext.max = value;
		if (value === 1) {
			this.#sorter.disable();
		} else {
			this.#sorter.enable();
		}
	}
	public get max(): number {
		return this.#pickerContext.max;
	}

	/**
	 * Max validation message. When not set, a localized message stating the maximum and how many items are over it is used.
	 * @type {string}
	 * @attr
	 * @default undefined
	 */
	@property({ type: String, attribute: 'max-message' })
	maxMessage?: string;

	public set selection(paths: Array<string>) {
		this.#pickerContext.setSelection(paths);
		this.#sorter.setModel(paths);
	}
	public get selection(): Array<string> {
		return this.#pickerContext.getSelection();
	}

	@property({ type: String })
	public override set value(selectionString: string | undefined) {
		this.selection = splitStringToArray(selectionString);
	}
	public override get value(): string | undefined {
		return this.selection.length > 0 ? this.selection.join(',') : undefined;
	}

	#hasWarnedPickableFilterDeprecation = false;

	/**
	 * @deprecated Deprecated since v17. Use `browsePickableFilter` instead. Scheduled for removal in Umbraco 21.
	 */
	@property({ type: Object, attribute: false })
	public set pickableFilter(value: ((item: UmbStaticFileItemModel) => boolean) | undefined) {
		if (value && !this.#hasWarnedPickableFilterDeprecation) {
			this.#hasWarnedPickableFilterDeprecation = true;
			new UmbDeprecation({
				deprecated: 'The `pickableFilter` property of umb-input-static-file',
				removeInVersion: '21.0.0',
				solution: 'Use `browsePickableFilter` instead.',
			}).warn();
		}
		this.browsePickableFilter = value;
	}
	public get pickableFilter(): ((item: UmbStaticFileItemModel) => boolean) | undefined {
		return this.browsePickableFilter;
	}

	/**
	 * Prevents items from being picked while browsing. Items for which this returns false are shown but cannot be picked.
	 */
	@property({ type: Object, attribute: false })
	public browsePickableFilter?: (item: UmbStaticFileItemModel) => boolean;

	@state()
	private _items?: Array<UmbStaticFileItemModel>;

	@state()
	private _statuses?: Array<UmbRepositoryItemsStatus>;

	#pickerContext = new UmbStaticFilePickerInputContext(this);

	constructor() {
		super();

		this.addValidator(
			'rangeUnderflow',
			() =>
				this.minMessage ||
				this.localize.term(
					'validation_entriesShort',
					this.min,
					(this.min ?? 0) - this.#pickerContext.getSelection().length,
				),
			() => isAboveZeroAndBelowMinimum(this.#pickerContext.getSelection().length, this.min),
		);

		this.addValidator(
			'rangeOverflow',
			() =>
				this.maxMessage ||
				this.localize.term(
					'validation_entriesExceed',
					this.max,
					this.#pickerContext.getSelection().length - (this.max ?? 0),
				),
			() => !!this.max && this.#pickerContext.getSelection().length > this.max,
		);

		this.observe(this.#pickerContext.selection, (selection) => (this.value = selection.join(',')), null);
		this.observe(this.#pickerContext.selectedItems, (selectedItems) => (this._items = selectedItems), null);
		this.observe(this.#pickerContext.statuses, (statuses) => (this._statuses = statuses), null);
	}

	protected override getFormElement() {
		return undefined;
	}

	#renderReplaceAction() {
		if (this.max !== 1) return nothing;
		return html`<uui-button label=${this.localize.term('actions_replace')} @click=${this.#openPicker}></uui-button>`;
	}

	override render() {
		if (!this._statuses) return nothing;
		return html`
			<uui-ref-list>
				${repeat(
					this._statuses,
					// Re-key on error state so the sorter re-evaluates `disabledItemSelector` when an item settles
					// into "not found" — the sorter only checks this when an element is first mounted.
					(status) => `${status.unique}:${status.state.type === 'error'}`,
					(status) => this.#renderItem(status),
				)}
			</uui-ref-list>
			${this.#renderAddButton()}
		`;
	}

	#openPicker() {
		this.#pickerContext.openPicker({
			pickableFilter: this.browsePickableFilter,
			multiple: this.max === 1 ? false : true,
			hideTreeRoot: true,
		});
	}

	#renderAddButton() {
		if (this.max === 1 && this.selection.length >= this.max) return;
		return html`
			<uui-button
				id="btn-add"
				look="placeholder"
				@click=${this.#openPicker}
				label=${this.localize.term('general_choose')}></uui-button>
		`;
	}

	#renderItem(status: UmbRepositoryItemsStatus) {
		const unique = status.unique;
		const item = this._items?.find((x) => x.unique === unique);
		const isError = status.state.type === 'error';

		return html`
			<umb-entity-item-ref
				id=${unique}
				.item=${item}
				?error=${isError}
				.errorMessage=${status.state.error}
				.errorDetail=${isError ? this.#serializer.toServerPath(unique) : undefined}
				?standalone=${this.max === 1}>
				<uui-action-bar slot="actions">
					${this.#renderReplaceAction()}
					<uui-button
						label=${this.localize.term('general_remove')}
						@click=${() => this.#pickerContext.requestRemoveItem(unique)}></uui-button>
				</uui-action-bar>
			</umb-entity-item-ref>
		`;
	}

	static override styles = [
		css`
			#btn-add {
				width: 100%;
			}
		`,
	];
}

export default UmbInputStaticFileElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-input-static-file': UmbInputStaticFileElement;
	}
}
