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

		if (this.value.onOpen && !this.item.selectable) {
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
		`,
	];
}

export default UmbDocumentTableColumnNameElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-document-table-column-name': UmbDocumentTableColumnNameElement;
	}
}
