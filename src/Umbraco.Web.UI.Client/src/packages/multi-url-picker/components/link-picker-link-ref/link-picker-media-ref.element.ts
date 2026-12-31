import { UmbLinkPickerLinkRefElement } from './link-picker-link-ref.element.js';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbMediaItemRepository, UmbMediaUrlRepository, umbGetMediaUrl } from '@umbraco-cms/backoffice/media';
import type { UmbMediaItemModel, UmbMediaUrlModel } from '@umbraco-cms/backoffice/media';
import { UMB_VARIANT_CONTEXT, umbResolveVariantName } from '@umbraco-cms/backoffice/variant';

/**
 * Renders a picked link to a media item.
 *
 * A media link holds its URL in the local link format, so the URL is resolved from the media item to
 * show what the user saw when they picked it. Culture variant media shows the name and file of the
 * culture being displayed.
 * @element umb-link-picker-media-ref
 * @slot actions - The actions available for this link.
 */
@customElement('umb-link-picker-media-ref')
export class UmbLinkPickerMediaRefElement extends UmbLinkPickerLinkRefElement {
	readonly #itemRepository = new UmbMediaItemRepository(this);
	readonly #urlRepository = new UmbMediaUrlRepository(this);

	#item?: UmbMediaItemModel;
	#urlItem?: UmbMediaUrlModel;
	#displayCulture?: string | null;
	#fallbackCulture?: string | null;

	constructor() {
		super();

		this.consumeContext(UMB_VARIANT_CONTEXT, (context) => {
			this.observe(
				context?.displayCulture,
				(displayCulture) => {
					this.#displayCulture = displayCulture;
					this.#applyCulture();
				},
				'_observeDisplayCulture',
			);
			this.observe(
				context?.fallbackCulture,
				(fallbackCulture) => {
					this.#fallbackCulture = fallbackCulture;
					this.#applyCulture();
				},
				'_observeFallbackCulture',
			);
		});
	}

	protected override async _requestName(unique: string) {
		const { data, error } = await this.#itemRepository.requestItems([unique]);
		if (error) return { error };

		this.#item = data?.[0];
		return { value: this.#item ? this.#getName(this.#item) : undefined };
	}

	protected override async _requestUrl(unique: string) {
		const { data, error } = await this.#urlRepository.requestItems([unique]);
		if (error) return { error };

		this.#urlItem = data?.[0];
		return { value: umbGetMediaUrl(this.#urlItem, this.#displayCulture) };
	}

	#getName(item: UmbMediaItemModel) {
		return item.variants?.length
			? umbResolveVariantName(item.variants, this.#displayCulture, this.#fallbackCulture)
			: item.name;
	}

	// The culture being displayed can change after the lookups, so what they resolved is re-applied for it.
	#applyCulture() {
		const unique = this.link?.unique;
		if (this.#item && this.#item.unique === unique && this._resolvedName !== undefined) {
			this._resolvedName = this.#getName(this.#item);
		}

		if (this.#urlItem && this.#urlItem.unique === unique && this._resolvedUrl !== undefined) {
			this._resolvedUrl = umbGetMediaUrl(this.#urlItem, this.#displayCulture);
		}
	}
}

declare global {
	interface HTMLElementTagNameMap {
		'umb-link-picker-media-ref': UmbLinkPickerMediaRefElement;
	}
}
