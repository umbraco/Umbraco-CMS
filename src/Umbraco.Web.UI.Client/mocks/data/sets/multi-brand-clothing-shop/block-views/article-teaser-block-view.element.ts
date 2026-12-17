import { UmbMockMultiBrandBlockViewBase } from './block-view-base.element.js';
import { umbMockMultiBrandBlockViewStyles } from './block-view.styles.js';
import { getDocumentName, getDocumentValue } from './block-view.utils.js';
import { css, customElement, html, nothing, state } from '@umbraco-cms/backoffice/external/lit';
import type { UmbDocumentDetailModel } from '@umbraco-cms/backoffice/document';

@customElement('umb-mock-multi-brand-article-teaser-block-view')
export class UmbMockMultiBrandArticleTeaserBlockView extends UmbMockMultiBrandBlockViewBase {
	@state()
	private _article?: UmbDocumentDetailModel;

	@state()
	private _imageUrl?: string;

	protected override async _load(isCurrent: () => boolean) {
		const article = await this._requestDocument(this.content?.article);
		const imageUrl = await this._requestMediaUrl(getDocumentValue(article, 'heroImage', this._culture));
		if (!isCurrent()) return;
		this._article = article;
		this._imageUrl = imageUrl;
	}

	override render() {
		if (!this._article) return html`<div class="body"><p class="lead">Pick an article</p></div>`;

		return html`
			<div class="media">${this._imageUrl ? html`<img src=${this._imageUrl} alt="" />` : nothing}</div>
			<div class="body">
				<span class="eyebrow">Article</span>
				<h4 class="title">${getDocumentName(this._article, this._culture)}</h4>
				<p class="lead">${getDocumentValue<string>(this._article, 'teaser', this._culture)}</p>
				<span class="cta">Read <span aria-hidden="true">→</span></span>
			</div>
		`;
	}

	static override styles = [
		umbMockMultiBrandBlockViewStyles,
		css`
			img {
				aspect-ratio: 3 / 2;
			}
		`,
	];
}

export default UmbMockMultiBrandArticleTeaserBlockView;

declare global {
	interface HTMLElementTagNameMap {
		'umb-mock-multi-brand-article-teaser-block-view': UmbMockMultiBrandArticleTeaserBlockView;
	}
}
