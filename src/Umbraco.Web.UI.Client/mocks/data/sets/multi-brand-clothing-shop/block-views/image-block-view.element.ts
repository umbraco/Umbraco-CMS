import { UmbMockMultiBrandBlockViewBase } from './block-view-base.element.js';
import { umbMockMultiBrandBlockViewStyles } from './block-view.styles.js';
import { css, customElement, html, nothing, state } from '@umbraco-cms/backoffice/external/lit';

@customElement('umb-mock-multi-brand-image-block-view')
export class UmbMockMultiBrandImageBlockView extends UmbMockMultiBrandBlockViewBase {
	@state()
	private _imageUrl?: string;

	protected override async _load(isCurrent: () => boolean) {
		const imageUrl = await this._requestMediaUrl(this.content?.image);
		if (!isCurrent()) return;
		this._imageUrl = imageUrl;
	}

	override render() {
		return html`
			<div class="media">
				${this._imageUrl ? html`<img src=${this._imageUrl} alt=${(this.content?.caption as string) ?? ''} />` : nothing}
			</div>
			${this.content?.caption
				? html`<div class="caption"><span class="eyebrow">${this.content.caption}</span></div>`
				: nothing}
		`;
	}

	static override styles = [
		umbMockMultiBrandBlockViewStyles,
		css`
			img {
				aspect-ratio: 4 / 3;
			}

			.caption {
				padding: var(--uui-size-space-1) var(--uui-size-space-3);
				border-top: 1px solid var(--uui-color-border);
			}
		`,
	];
}

export default UmbMockMultiBrandImageBlockView;

declare global {
	interface HTMLElementTagNameMap {
		'umb-mock-multi-brand-image-block-view': UmbMockMultiBrandImageBlockView;
	}
}
