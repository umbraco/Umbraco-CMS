import { css, customElement, html, ifDefined, property, state } from '@umbraco-cms/backoffice/external/lit';
import { generateAlias, UMB_ALIAS_PATTERN } from '@umbraco-cms/backoffice/utils';
import { UmbChangeEvent } from '@umbraco-cms/backoffice/event';
import { UMB_VALIDATION_EMPTY_LOCALIZATION_KEY, UmbFormControlMixin } from '@umbraco-cms/backoffice/validation';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UUIInputEvent } from '@umbraco-cms/backoffice/external/uui';
import type { UUIInputElement } from '@umbraco-cms/backoffice/external/uui';

/**
 * @element umb-input-with-alias
 * @slot append - Content shown at the end of the input, after the alias.
 */
@customElement('umb-input-with-alias')
export class UmbInputWithAliasElement extends UmbFormControlMixin<string, typeof UmbLitElement, undefined>(
	UmbLitElement,
) {
	@property({ type: String })
	name?: string;

	@property({ type: String })
	label: string = '';

	@property({ type: String })
	placeholder?: string;

	@property({ type: String, reflect: false })
	alias = '';

	@property({ type: Boolean, reflect: true })
	required: boolean = false;

	@property({ type: Boolean, reflect: true })
	readonly = false;

	@property({ type: Boolean, reflect: true, attribute: 'alias-readonly' })
	aliasReadonly = false;

	@property({ type: Boolean, attribute: 'auto-generate-alias' })
	autoGenerateAlias?: boolean;

	@property({ type: String, attribute: 'alias-pattern' })
	aliasPattern: string = UMB_ALIAS_PATTERN;

	/**
	 * The function used to generate the alias from the name. Defaults to `generateAlias`.
	 * Set it when the alias has other rules, for example one that may start with a digit.
	 */
	@property({ attribute: false })
	aliasGenerator: (text: string) => string = generateAlias;

	@property({ type: String, attribute: 'autocomplete' })
	autocomplete?: string;

	@state()
	private _aliasLocked = true;

	protected override firstUpdated(): void {
		this.addValidator(
			'valueMissing',
			() => UMB_VALIDATION_EMPTY_LOCALIZATION_KEY,
			() => this.required && !this.value,
		);

		this.addValidator(
			'patternMismatch',
			() => this.localize.term('validation_aliasInvalidFormat'),
			() => {
				if (!this.alias) return false;
				try {
					const re = new RegExp(this.aliasPattern);
					return !re.test(this.alias);
				} catch {
					return false;
				}
			},
		);

		this.shadowRoot?.querySelectorAll<UUIInputElement>('uui-input').forEach((x) => this.addFormControlElement(x));
	}

	override focus() {
		return this.shadowRoot?.querySelector<UUIInputElement>('uui-input')?.focus();
	}

	#onNameChange(e: UUIInputEvent) {
		if (!(e instanceof UUIInputEvent)) return;

		const target = e.composedPath()[0] as UUIInputElement;

		if (typeof target?.value === 'string') {
			this.value = e.target.value.toString();
			if (this.autoGenerateAlias && this._aliasLocked) {
				// Generate alias if it's locked and auto-generate is enabled
				this.alias = this.aliasGenerator(this.value);
			}

			this.dispatchEvent(new UmbChangeEvent());
		}
	}

	#onAliasChange(e: UUIInputEvent) {
		e.stopPropagation();
		if (!(e instanceof UUIInputEvent)) return;

		const target = e.composedPath()[0] as UUIInputElement;

		if (typeof target?.value === 'string') {
			this.alias = target.value;
			this.dispatchEvent(new UmbChangeEvent());
		}
	}
	#onAliasBlur() {
		// If the alias is empty, then try to generate one [NL]
		if (!this.alias && this._aliasLocked === false) {
			this.alias = this.aliasGenerator(this.value ?? '');
			this.dispatchEvent(new UmbChangeEvent());
		}
		this._aliasLocked = true;
	}

	#onToggleAliasLock(event: CustomEvent) {
		this._aliasLocked = !this._aliasLocked;
		if (!this.alias && this._aliasLocked) {
			// Reenable auto-generate if alias is empty and locked.
			this.autoGenerateAlias = true;
		} else {
			this.autoGenerateAlias = false;
		}

		if (!this._aliasLocked) {
			const input = event.target as UUIInputElement;
			input?.focus();
			requestAnimationFrame(() => {
				input?.select();
			});
		}
	}

	override render() {
		const nameLabel = this.label || this.localize.term('placeholders_entername');
		const aliasLabel = this.localize.term('placeholders_enterAlias');

		return html`
			<uui-input
				id="name"
				name=${ifDefined(this.name)}
				placeholder=${ifDefined(this.placeholder)}
				.autocomplete=${this.autocomplete}
				label=${nameLabel}
				.value=${this.value ?? ''}
				@input=${this.#onNameChange}
				?required=${this.required}
				?readonly=${this.readonly}>
				${!this.readonly
					? html`
							<uui-input-lock
								name=${ifDefined(this.name ? `${this.name}-alias` : undefined)}
								slot="append"
								label=${aliasLabel}
								placeholder=${aliasLabel}
								.value=${this.alias}
								.autocomplete=${this.autocomplete}
								?auto-width=${!!this.value}
								?locked=${this._aliasLocked && !this.aliasReadonly}
								?readonly=${this._aliasLocked || this.aliasReadonly}
								?required=${this.required}
								@input=${this.#onAliasChange}
								@blur=${this.#onAliasBlur}
								@lock-change=${this.#onToggleAliasLock}>
							</uui-input-lock>
						`
					: html`<span id="alias" class="muted" slot="append">${this.alias}</span>`}
				<slot name="append" slot="append"></slot>
			</uui-input>
		`;
	}

	static override readonly styles = css`
		:host {
			display: contents;
		}
		#name {
			width: 100%;
			flex: 1 1 auto;
			align-items: center;
		}

		uui-input-lock {
			transition: opacity 80ms;
			&.muted {
				opacity: 0.55;
				padding: var(--uui-size-1, 3px) var(--uui-size-space-3, 9px);
			}
		}

		:host(:invalid:not([pristine])) {
			color: var(--uui-color-invalid);
		}
		:host(:invalid:not([pristine])) > uui-input {
			border-color: var(--uui-color-invalid);
		}
		:host(:not(invalid):not(:hover):not(:focus-within)) uui-input-lock {
			--uui-button-contrast: transparent;
			--uui-input-background-color-readonly: transparent;
		}
	`;
}

export { UmbInputWithAliasElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'umb-input-with-alias': UmbInputWithAliasElement;
	}
}
