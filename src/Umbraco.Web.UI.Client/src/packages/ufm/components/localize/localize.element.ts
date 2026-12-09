import { umbUfmSanitize } from '../../contexts/ufm-sanitize.js';
import { UmbUfmElementBase } from '../ufm-element-base.js';
import { css, customElement, property, unsafeHTML } from '@umbraco-cms/backoffice/external/lit';
import type { PropertyValues } from '@umbraco-cms/backoffice/external/lit';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';

@customElement('ufm-localize')
export class UmbUfmLocalizeElement extends UmbUfmElementBase {
	// Elements that resolve a term or render UFM again. A term containing one could reference itself, directly
	// or through another term, and render without end.
	private static readonly _forbiddenTags = ['ufm-localize', 'umb-ufm-render'];

	@property()
	alias?: string;

	// Resolved on every update, not once when `alias` is set: `UmbLocalizationController` re-renders its host when
	// a looked-up key's term set changes (a late-loading term set, or a backoffice language change).
	protected override willUpdate(changedProperties: PropertyValues<this>) {
		super.willUpdate(changedProperties);
		if (this.alias) {
			this.value = this.localize.term(this.alias);
		}
	}

	// A term may contain markup, as with <umb-localize>. It is sanitised because, when no term exists, the
	// alias itself (author-supplied token text) is what gets rendered. Filters are string tools that would
	// cut or alter the markup, so a filtered term stays text.
	override render() {
		const value = super.render();
		if (this.filters || typeof value !== 'string') return value;
		return unsafeHTML(umbUfmSanitize(value, { FORBID_TAGS: UmbUfmLocalizeElement._forbiddenTags }));
	}

	static override readonly styles = [
		UmbTextStyles,
		css`
			:host {
				display: contents;
			}
		`,
	];
}

export { UmbUfmLocalizeElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'ufm-localize': UmbUfmLocalizeElement;
	}
}
