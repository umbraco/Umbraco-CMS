import { UmbUfmElementBase } from '../ufm-element-base.js';
import { css, customElement, property, unsafeHTML } from '@umbraco-cms/backoffice/external/lit';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';

@customElement('ufm-localize')
export class UmbUfmLocalizeElement extends UmbUfmElementBase {
	@property()
	public set alias(value: string | undefined) {
		if (!value) return;
		this.#alias = value;
		this.value = this.localize.term(value);
	}
	public get alias(): string | undefined {
		return this.#alias;
	}
	#alias?: string;

	// A term is developer-authored, not database content, so rendering it as markup mirrors <umb-localize>.
	override render() {
		const value = super.render();
		return typeof value === 'string' ? unsafeHTML(value) : value;
	}

	static override readonly styles = [
		UmbTextStyles,
		css`
			:host {
				display: contents;
			}

			* {
				max-width: 100%;
				word-wrap: break-word;
			}

			code {
				font-family: var(--uui-font-monospace, monospace);
				white-space: pre-wrap;
				background-color: var(--uui-color-background);
				border-radius: var(--uui-border-radius);
				padding: 0.2em 0.4em;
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
