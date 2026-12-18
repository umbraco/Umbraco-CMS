import type { UmbEditableDocumentCollectionItemModel } from '../../../types.js';
import { UmbDocumentItemDataResolver } from '../../../../item/index.js';
import { css, customElement, html, nothing, property, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import type { UmbTableColumn, UmbTableColumnLayoutElement, UmbTableItem } from '@umbraco-cms/backoffice/components';

@customElement('umb-document-table-column-name')
export class UmbDocumentTableColumnNameElement extends UmbLitElement implements UmbTableColumnLayoutElement {
	#resolver = new UmbDocumentItemDataResolver(this);

	@state()
	private _name = '';

	/**
	 * Indicates whether the document is a draft, this is controlled internally but present as an attribute as it affects styling.
	 * @internal
	 */
	@property({ type: Boolean, reflect: true, attribute: 'draft' })
	protected _isDraft = false;

	column!: UmbTableColumn;
	item!: UmbTableItem;

	@property({ attribute: false })
	public set value(value: UmbEditableDocumentCollectionItemModel) {
		this.#value = value;

		if (value.item) {
			this.#resolver.setData(value.item);
		}
	}
	public get value(): UmbEditableDocumentCollectionItemModel {
		return this.#value;
	}
	#value!: UmbEditableDocumentCollectionItemModel;

	constructor() {
		super();
		this.#resolver.observe(this.#resolver.name, (name) => (this._name = name || ''));
		this.#resolver.observe(this.#resolver.isDraft, (isDraft) => (this._isDraft = isDraft ?? false));
	}

	#onOpenClick(e: Event) {
		e.stopPropagation();
		this.value.onOpen?.();
	}

	override render() {
		if (!this.value) return nothing;
		if (!this._name) return nothing;

		if (this.value.href) {
			return html`<uui-button compact href=${this.value.href} label=${this._name}></uui-button>`;
		}

		if (this.value.onOpen) {
			return html`<uui-button compact label=${this._name} @click=${this.#onOpenClick}>${this._name}</uui-button>`;
		}

		return html`<span>${this._name}</span>`;
	}

	static override styles = [
		css`
			/* The cap keeps long names from taking the other columns' width; the minimum, which column sizing ignores, fills the column. */
			:host {
				display: block;
				max-inline-size: 300px;
				min-inline-size: 100%;
			}

			uui-button {
				text-align: left;
			}

			/* Dims from the text colour, as the tree does, since a dimmed link colour falls below AA contrast. */
			:host([draft]) {
				--uui-button-contrast: var(--uui-color-text);
				--uui-button-contrast-hover: var(--uui-color-text);
				opacity: 0.6;
			}
		`,
	];
}

export default UmbDocumentTableColumnNameElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-document-table-column-name': UmbDocumentTableColumnNameElement;
	}
}
