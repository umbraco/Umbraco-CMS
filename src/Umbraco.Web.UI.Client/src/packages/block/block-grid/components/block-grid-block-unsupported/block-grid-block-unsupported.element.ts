import { UMB_BLOCK_ENTRY_CONTEXT } from '../../../block/context/block-entry.context-token.js';
import { getUnsupportedBlockMessageKeys } from '../../../block/utils/get-unsupported-block-message-keys.function.js';
import type { UmbBlockExternalContentFailureReason } from '../../../block/types.js';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { css, customElement, html, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';

@customElement('umb-block-grid-block-unsupported')
export class UmbBlockGridBlockUnsupportedElement extends UmbLitElement {
	@state()
	private _externalContentFailure?: UmbBlockExternalContentFailureReason;

	constructor() {
		super();
		this.consumeContext(UMB_BLOCK_ENTRY_CONTEXT, (context) => {
			this.observe(
				context?.externalContentFailure,
				(failure) => (this._externalContentFailure = failure),
				'observeExternalContentFailure',
			);
		});
	}

	override render() {
		const keys = getUnsupportedBlockMessageKeys(this._externalContentFailure);
		return html`
			<div id="host">
				<div id="open-part">
					${this.#renderBlockInfo(keys.nameKey)}
					<slot></slot>
					<slot name="tag"></slot>
				</div>
				${this.#renderInside(keys.descriptionKey)}
			</div>
		`;
	}

	#renderBlockInfo(nameKey: string) {
		return html`
			<span id="content">
				<span id="icon">
					<umb-icon name="icon-alert"></umb-icon>
				</span>
				<div id="info">
					<span id="name">${this.localize.term(nameKey)}</span>
				</div>
			</span>
		`;
	}

	#renderInside(descriptionKey: string) {
		return html`
			<div id="inside" draggable="false">
				${this.localize.term(descriptionKey)}
				<umb-block-grid-areas-container slot="areas"></umb-block-grid-areas-container>
			</div>
		`;
	}

	static override styles = [
		UmbTextStyles,
		css`
			umb-block-grid-areas-container::part(area) {
				margin: var(--uui-size-2);
			}

			#exposeButton {
				width: 100%;
				min-height: var(--uui-size-16);
			}

			#host {
				position: relative;
				display: block;
				width: 100%;
				margin-bottom: 1px;

				box-sizing: border-box;
				border-radius: var(--uui-border-radius);
				background-color: var(--uui-color-surface);

				border: 1px solid var(--uui-color-border);
				transition: border-color 80ms;

				min-width: 250px;
			}
			#open-part + * {
				border-top: 1px solid var(--uui-color-border);
			}
			#open-part {
				cursor: default;
				transition: border-color 80ms;
			}
			#host {
				border-color: var(--uui-color-disabled-standalone);
			}

			:host([unpublished]) #open-part #content {
				opacity: 0.6;
			}

			slot[name='tag'] {
				flex-grow: 1;

				display: flex;
				justify-content: flex-end;
				align-items: center;
			}

			#content {
				align-self: stretch;
				line-height: normal;
				display: flex;
				position: relative;
				align-items: center;
			}

			#open-part {
				color: inherit;
				text-decoration: none;

				display: flex;
				text-align: start;
				align-items: center;
				justify-content: flex-start;
				width: 100%;
				border: none;
				background: none;

				min-height: var(--uui-size-16);
				padding: calc(var(--uui-size-2) + 1px);
			}

			#icon {
				font-size: 1.2em;
				margin-inline-start: var(--uui-size-2);
				margin-inline-end: var(--uui-size-1);
			}

			#info {
				display: flex;
				flex-direction: column;
				align-items: start;
				justify-content: center;
				height: 100%;
				padding-inline-start: var(--uui-size-2, 6px);
			}

			#name {
				font-weight: 700;
			}

			uui-tag {
				margin-inline-start: 0.5em;
				margin-bottom: -0.3em;
				margin-top: -0.3em;
				vertical-align: text-top;
			}

			#inside {
				position: relative;
				display: block;
				padding: calc(var(--uui-size-layout-1));
			}
		`,
	];
}

export default UmbBlockGridBlockUnsupportedElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-block-grid-block-unsupported': UmbBlockGridBlockUnsupportedElement;
	}
}
