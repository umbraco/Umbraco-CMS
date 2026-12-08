import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import {
	css,
	customElement,
	html,
	property,
	state,
	when,
	createRef,
	ref,
	type Ref,
} from '@umbraco-cms/backoffice/external/lit';
import { monaco } from '@umbraco-cms/backoffice/external/monaco-editor';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';

/**
 *  A simple styled box for showing code-based error messages or blocks od code.
 *  @slot - the default slot where the full message resides
 */
@customElement('umb-code-block')
export class UmbCodeBlockElement extends UmbLitElement {
	@property()
	language = '';

	@property({ type: Boolean })
	copy = false;

	@state()
	private _copyState: 'idle' | 'success' = 'idle';

	private _codeRef: Ref<HTMLElement> = createRef();
	private _rawCode = '';
	private _lastSignature = '';

	get codeLang() {
		const lang = this.language.toLowerCase();

		switch (lang) {
			case 'c#':
			case 'csharp':
				return 'csharp';
			case 'js':
			case 'javascript':
				return 'javascript';
			case 'ts':
			case 'typescript':
				return 'typescript';
			default:
				return lang || 'plaintext';
		}
	}

	#notificationContext?: UmbNotificationContext;

	constructor() {
		super();
		this.consumeContext(UMB_NOTIFICATION_CONTEXT, (instance) => (this.#notificationContext = instance));
	}

	async copyCode() {
		const text = this.textContent;
		if (!text) return;

		try {
			// navigator.clipboard only exists in secure contexts (https or localhost) and the
			// write can also be denied by permissions policy, so failures must be surfaced.
			await navigator.clipboard.writeText(text);
			this._copyState = 'success';
			setTimeout(() => {
				this._copyState = 'idle';
			}, 2000);
		} catch {
			this.#notificationContext?.peek('danger', {
				data: { message: this.localize.term('speechBubbles_cannotCopyToClipboard') },
			});
		}
	}

	async copyCode() {
		if (!this._rawCode) return;

		await navigator.clipboard.writeText(this._rawCode);

		this._copyState = 'success';
		setTimeout(() => (this._copyState = 'idle'), 2000);
	}

	override render() {
		return html`
			${this.#renderHeader()}
			<pre dir="ltr"><uui-scroll-container><code id="code" data-lang=${this.codeLang} ${ref(
				this._codeRef,
			)}></code></uui-scroll-container></pre>
			<slot @slotchange=${this.#onSlotChanged} style="display:none;"></slot>
		`; // Avoid breaks between elements of <pre></pre>
	}

	async #onSlotChanged(event: Event) {
		const slot = event.target as HTMLSlotElement;

		const nodes = slot.assignedNodes({ flatten: true });

		this._rawCode = nodes.map((n) => n.textContent ?? '').join('');

		await this.updateComplete;
		this.#highlight();
	}

	async #highlight() {
		const el = this._codeRef.value;
		if (!el || !this._rawCode) return;

		const signature = `${this.codeLang}:${this._rawCode}`;

		// Skip if nothing changed
		if (this._lastSignature === signature) {
			return;
		}

		el.textContent = this._rawCode;

		// Apply highlighting
		await monaco.editor.colorizeElement(el, {
			mimeType: this.#mapToMime(this.codeLang),
		});

		// Store new state
		this._lastSignature = signature;
	}

	#mapToMime(lang: string) {
		switch (lang) {
			case 'css':
				return 'text/css';
			case 'json':
				return 'application/json';
			case 'javascript':
				return 'text/javascript';
			case 'typescript':
				return 'text/typescript';
			case 'csharp':
				return 'text/x-csharp';
			default:
				return 'text/plain';
		}
	}

	// Re-highlight if language changes
	protected override updated(changed: Map<string, unknown>) {
		if (changed.has('language')) {
			this.updateComplete.then(() => this.#highlight());
		}
	}

	#renderHeader() {
		if (!this.language && !this.copy) return;
		return html`
			<div id="header">
				<span id="lang" dir="auto">${this.language}</span>
				${when(
					this.copy,
					() => html`
						<uui-button
							.label=${this._copyState === 'idle'
								? this.localize.term('general_copy')
								: this.localize.term('general_copied')}
							@click=${this.copyCode}
							compact>
							${when(
								this._copyState === 'idle',
								() => html`<uui-icon name="copy"></uui-icon> <umb-localize key="general_copy">Copy</umb-localize>`,
								() =>
									html`<uui-icon name="check"></uui-icon> <umb-localize key="general_copied">Copied!</umb-localize>`,
							)}
						</uui-button>
					`,
				)}
			</div>
		`;
	}

	static override readonly styles = [
		UmbTextStyles,
		css`
			:host {
				display: block;
				background-color: var(--uui-color-surface);
				border: 1px solid var(--uui-color-border);
				border-radius: var(--uui-border-radius);
			}

			uui-scroll-container {
				overflow-y: auto;
				overflow-wrap: anywhere;
			}

			pre {
				font-family: monospace;
				color: #303033;
				display: block;
				margin: 0;
				overflow-x: auto;
				padding: var(--uui-size-space-3);
			}

			pre,
			code {
				word-wrap: normal;
				white-space: pre;
				color: var(--uui-color-text);
			}

			#header {
				display: flex;
				justify-content: space-between;
				align-items: center;
				border-bottom: 1px solid var(--uui-color-border);
			}

			#header uui-button {
				margin-right: var(--uui-size-space-1);
			}

			#lang {
				margin-inline-start: var(--uui-size-space-3);
			}
		`,
	];
}

declare global {
	interface HTMLElementTagNameMap {
		'umb-code-block': UmbCodeBlockElement;
	}
}
