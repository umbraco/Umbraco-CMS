import type { UmbMediaItemModel } from '../repository/item/types.js';
import type { UmbMediaSearchItemModel } from './types.js';
import {
	classMap,
	css,
	customElement,
	html,
	nothing,
	property,
	state,
	when,
} from '@umbraco-cms/backoffice/external/lit';
import { UMB_APP_LANGUAGE_CONTEXT } from '@umbraco-cms/backoffice/language';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import type { UmbSearchResultItemModel } from '@umbraco-cms/backoffice/search';
import { umbResolveVariantName } from '@umbraco-cms/backoffice/variant';

@customElement('umb-media-search-result-item')
export class UmbMediaSearchResultItemElement extends UmbLitElement {
	@property({ type: Object })
	item?: UmbSearchResultItemModel & UmbMediaSearchItemModel;

	@state()
	private _currentCulture?: string;

	@state()
	private _defaultCulture?: string;

	constructor() {
		super();

		this.consumeContext(UMB_APP_LANGUAGE_CONTEXT, (context) => {
			this.observe(context?.appLanguageCulture, (culture) => (this._currentCulture = culture));
			this.observe(context?.appDefaultLanguage, (language) => (this._defaultCulture = language?.unique));
		});
	}

	#getAncestorName(ancestor: UmbMediaItemModel) {
		const variant =
			ancestor.variants.find((x) => x.culture === this._currentCulture) ??
			ancestor.variants.find((x) => x.culture === this._defaultCulture) ??
			ancestor.variants[0];
		return variant?.name || ancestor.name || '(Untitled)';
	}

	override render() {
		if (!this.item) return nothing;
		const classes = { trashed: this.item.isTrashed };
		return html`
			${when(
				this.item.mediaType.icon ?? this.item.icon,
				(icon) => html`<umb-icon name=${icon}></umb-icon>`,
				() => html`<uui-icon name="icon-picture"></uui-icon>`,
			)}
			<span class=${classMap(classes)}>
				${umbResolveVariantName(this.item.variants, this._currentCulture, this._defaultCulture)}
				${when(
					this.item.ancestors?.length,
					() =>
						html`<small class="ancestors"
							>${this.item?.ancestors?.map((a) => this.#getAncestorName(a)).join(' / ')}</small
						>`,
				)}
			</span>
			<div class="extra">
				${when(
					this.item.isTrashed,
					() => html`
						<uui-tag look="secondary">
							<umb-localize key="mediaPicker_trashed">Trashed</umb-localize>
						</uui-tag>
					`,
				)}
			</div>
		`;
	}

	static override styles = [
		css`
			:host {
				border-radius: var(--uui-border-radius);
				outline-offset: -3px;
				padding: var(--uui-size-space-3) var(--uui-size-space-5);

				display: flex;
				gap: var(--uui-size-space-3);
				align-items: center;

				width: 100%;

				> span {
					flex: 1;

					&.trashed {
						text-decoration: line-through;
						opacity: 0.6;
					}
					> .ancestors {
						display: block;
						opacity: 0.6;
						font-size: 0.7rem;
						font-weight: 400;
					}
				}
			}
		`,
	];
}

export { UmbMediaSearchResultItemElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'umb-media-search-result-item': UmbMediaSearchResultItemElement;
	}
}
