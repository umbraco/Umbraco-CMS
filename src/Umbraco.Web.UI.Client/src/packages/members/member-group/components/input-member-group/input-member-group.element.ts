import type { UmbMemberGroupItemModel } from '../../types.js';
import { UMB_EDIT_MEMBER_GROUP_WORKSPACE_PATH_PATTERN } from '../../paths.js';
import { UmbMemberGroupPickerInputContext } from './input-member-group.context.js';
import {
	css,
	customElement,
	html,
	ifDefined,
	nothing,
	property,
	repeat,
	state,
	when,
} from '@umbraco-cms/backoffice/external/lit';
import { splitStringToArray, UmbDeprecation } from '@umbraco-cms/backoffice/utils';
import { UUIBlinkAnimationValue, UUIBlinkKeyframes } from '@umbraco-cms/backoffice/external/uui';
import { UmbChangeEvent } from '@umbraco-cms/backoffice/event';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UmbModalRouteRegistrationController } from '@umbraco-cms/backoffice/router';
import { UmbSorterController } from '@umbraco-cms/backoffice/sorter';
import { UMB_WORKSPACE_MODAL, umbGenerateWorkspaceLink } from '@umbraco-cms/backoffice/workspace';
import {
	isAboveZeroAndBelowMinimum,
	UMB_VALIDATION_EMPTY_LOCALIZATION_KEY,
	UmbFormControlMixin,
} from '@umbraco-cms/backoffice/validation';
import type { UmbRepositoryItemsStatus } from '@umbraco-cms/backoffice/repository';
import '@umbraco-cms/backoffice/entity-item';

@customElement('umb-input-member-group')
export class UmbInputMemberGroupElement extends UmbFormControlMixin<string, typeof UmbLitElement>(
	UmbLitElement,
	undefined,
) {
	#sorter = new UmbSorterController<string>(this, {
		getUniqueOfElement: (element) => {
			return element.id;
		},
		getUniqueOfModel: (modelEntry) => {
			return modelEntry;
		},
		identifier: 'Umb.SorterIdentifier.InputMemberGroup',
		itemSelector: 'uui-ref-node',
		containerSelector: 'uui-ref-list',
		onChange: ({ model }) => {
			this.selection = model;
			this.dispatchEvent(new UmbChangeEvent());
		},
	});

	/**
	 * This is a minimum amount of selected items in this input.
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
	 * This is a maximum amount of selected items in this input.
	 * @type {number}
	 * @attr
	 * @default
	 */
	@property({ type: Number })
	public set max(value: number) {
		this.#pickerContext.max = value;
		this.#updateSorterEnabled();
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

	public set selection(ids: Array<string>) {
		this.#pickerContext.setSelection(ids);
		this.#sorter.setModel(ids);
	}
	public get selection(): Array<string> {
		return this.#pickerContext.getSelection();
	}

	@property({ type: String })
	public override set value(selectionString: string | undefined) {
		this.selection = splitStringToArray(selectionString);
		super.value = selectionString;
	}
	public override get value(): string | undefined {
		return this.selection.length > 0 ? this.selection.join(',') : undefined;
	}

	#hasWarnedFilterDeprecation = false;

	/**
	 * @deprecated Deprecated since v17. Filtering member groups on the client breaks server-side pagination. Use `browsePickableFilter` to prevent member groups from being picked instead. Scheduled for removal in Umbraco 21.
	 */
	@property({ type: Object, attribute: false })
	public set filter(value: ((memberGroup: UmbMemberGroupItemModel) => boolean) | undefined) {
		if (value && !this.#hasWarnedFilterDeprecation) {
			this.#hasWarnedFilterDeprecation = true;
			new UmbDeprecation({
				deprecated: 'The `filter` property of umb-input-member-group',
				removeInVersion: '21.0.0',
				solution: 'Use `browsePickableFilter` to prevent member groups from being picked instead.',
			}).warn();
		}
		this.#filter = value;
	}
	public get filter(): (memberGroup: UmbMemberGroupItemModel) => boolean {
		return this.#filter ?? (() => true);
	}
	#filter?: (memberGroup: UmbMemberGroupItemModel) => boolean;

	/**
	 * Prevents items from being picked while browsing. Items for which this returns false are shown but cannot be picked.
	 */
	@property({ type: Object, attribute: false })
	public browsePickableFilter?: (memberGroup: UmbMemberGroupItemModel) => boolean;

	/**
	 * Sets the input to readonly mode, meaning value cannot be changed but still able to read and select its content.
	 * @type {boolean}
	 * @attr
	 * @default
	 */
	@property({ type: Boolean, reflect: true })
	public get readonly() {
		return this.#readonly;
	}
	public set readonly(value) {
		this.#readonly = value;

		this.#updateSorterEnabled();
	}
	#readonly = false;

	#updateSorterEnabled() {
		if (this.readonly || this.max === 1) {
			this.#sorter.disable();
		} else {
			this.#sorter.enable();
		}
	}

	/**
	 * Sets the input to required, meaning validation will fail if the value is empty.
	 * @type {boolean}
	 */
	@property({ type: Boolean })
	required?: boolean;
	@property({ type: String })
	requiredMessage?: string;

	@state()
	private _editMemberGroupPath = '';

	@state()
	private _items?: Array<UmbMemberGroupItemModel>;

	@state()
	private _statuses?: Array<UmbRepositoryItemsStatus>;

	#pickerContext = new UmbMemberGroupPickerInputContext(this);

	constructor() {
		super();

		new UmbModalRouteRegistrationController(this, UMB_WORKSPACE_MODAL)
			.addAdditionalPath('member-group')
			.onSetup(() => {
				return { data: { entityType: 'member-group', preset: {} } };
			})
			.observeRouteBuilder((routeBuilder) => {
				this._editMemberGroupPath = routeBuilder({});
			});

		this.addValidator(
			'valueMissing',
			() => this.requiredMessage ?? UMB_VALIDATION_EMPTY_LOCALIZATION_KEY,
			() => !this.readonly && !!this.required && (this.value === undefined || this.value === null || this.value === ''),
		);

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

	#openPicker() {
		this.#pickerContext.openPicker({
			filter: this.#filter,
			pickableFilter: this.browsePickableFilter,
		});
	}

	#removeItem(unique: string) {
		this.#pickerContext.requestRemoveItem(unique);
	}

	#renderReplaceAction() {
		if (this.readonly || this.max !== 1) return nothing;
		return html`<uui-button label=${this.localize.term('actions_replace')} @click=${this.#openPicker}></uui-button>`;
	}

	override render() {
		return html`${this.#renderItems()} ${this.#renderAddButton()}`;
	}

	#renderItems() {
		if (!this._statuses) return;
		return html`
			<uui-ref-list>
				${repeat(
					this._statuses,
					(status) => status.unique,
					(status) => {
						const unique = status.unique;
						const item = this._items?.find((x) => x.unique === unique);
						const isError = status.state.type === 'error';

						// For error state, use umb-entity-item-ref
						if (isError) {
							return html`
								<umb-entity-item-ref
									id=${unique}
									?error=${true}
									.errorMessage=${status.state.error}
									.errorDetail=${unique}
									readonly
									?standalone=${this.max === 1}>
									${when(
										!this.readonly,
										() => html`
											<uui-action-bar slot="actions">
												${this.#renderReplaceAction()}
												<uui-button
													label=${this.localize.term('general_remove')}
													@click=${() => this.#removeItem(unique)}></uui-button>
											</uui-action-bar>
										`,
									)}
								</umb-entity-item-ref>
							`;
						}

						// For successful items, use uui-ref-node
						if (!item) return nothing;
						const link = umbGenerateWorkspaceLink({
							pattern: UMB_EDIT_MEMBER_GROUP_WORKSPACE_PATH_PATTERN,
							params: { unique },
							routePath: this._editMemberGroupPath,
						});
						return html`
							<uui-ref-node
								name=${item.name}
								id=${unique}
								href=${link.href}
								target=${ifDefined(link.target)}
								?readonly=${this.readonly}>
								<uui-action-bar slot="actions">
									${this.#renderReplaceAction()}
									${when(
										!this.readonly,
										() =>
											html`<uui-button
												@click=${() => this.#removeItem(unique)}
												label=${this.localize.term('general_remove')}></uui-button>`,
									)}
								</uui-action-bar>
								<umb-icon slot="icon" name="icon-users"></umb-icon>
							</uui-ref-node>
						`;
					},
				)}
			</uui-ref-list>
		`;
	}

	#renderAddButton() {
		if (this.max === 1 && this.selection.length >= this.max) return nothing;
		if (this.readonly && this.selection.length > 0) {
			return nothing;
		} else {
			return html`<uui-button
				id="btn-add"
				look="placeholder"
				@click=${this.#openPicker}
				label=${this.localize.term('general_choose')}
				?disabled=${this.readonly}></uui-button>`;
		}
	}

	static override styles = [
		UUIBlinkKeyframes,
		css`
			#btn-add {
				width: 100%;
			}

			uui-ref-node::after {
				content: '';
				position: absolute;
				z-index: 1;
				pointer-events: none;
				inset: 0;
				border: 1px solid transparent;
				border-radius: var(--uui-border-radius);

				transition: border-color 240ms ease-in;
			}

			uui-ref-node[drag-placeholder] {
				--uui-color-focus: transparent;
				color: transparent;
			}

			uui-ref-node[drag-placeholder]::after {
				display: block;
				border-width: 2px;
				border-color: var(--uui-color-interactive-emphasis);
				animation: ${UUIBlinkAnimationValue};
			}
			uui-ref-node[drag-placeholder]::before {
				content: '';
				position: absolute;
				pointer-events: none;
				inset: 0;
				border-radius: var(--uui-border-radius);
				background-color: var(--uui-color-interactive-emphasis);
				opacity: 0.12;
			}
			uui-ref-node[drag-placeholder] > * {
				transition: opacity 50ms 16ms;
				opacity: 0;
			}
		`,
	];
}

export default UmbInputMemberGroupElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-input-member-group': UmbInputMemberGroupElement;
	}
}
