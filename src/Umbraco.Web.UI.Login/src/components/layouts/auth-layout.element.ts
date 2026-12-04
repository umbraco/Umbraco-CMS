import { css, customElement, html, nothing, property, when } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import type { CSSResultGroup, PropertyValueMap } from '@umbraco-cms/backoffice/external/lit';

/**
 * The auth layout component.
 *
 * @element umb-auth-layout
 * @slot - The content of the layout
 * @cssprop --umb-login-background - The background of the layout (default: --uui-color-background)
 * @cssprop --umb-login-primary-color - The color of the headline and buttons (default: --uui-color-default)
 * @cssprop --umb-login-text-color - The color of the text (default: --uui-color-text)
 * @cssprop --umb-login-header-font-size - The font-size of the headline (default: 3rem)
 * @cssprop --umb-login-header-font-size-large - The font-size of the headline on large screens (default: 4rem)
 * @cssprop --umb-login-header-secondary-font-size - The font-size of the secondary headline (default: 2.4rem)
 * @cssprop --umb-login-image - The background of the image wrapper (default: the value of the backgroundImage property)
 * @cssprop --umb-login-image-display - The display of the image wrapper (default: flex)
 * @cssprop --umb-login-image-border-radius - The border-radius of the image wrapper (default: 38px)
 * @cssprop --umb-login-content-background - The background of the content wrapper (default: none)
 * @cssprop --umb-login-content-display - The display of the content wrapper (default: flex)
 * @cssprop --umb-login-content-width - The width of the content wrapper (default: 100%)
 * @cssprop --umb-login-content-height - The height of the content wrapper (default: 100%)
 * @cssprop --umb-login-content-border-radius - The border-radius of the content wrapper (default: 0)
 * @cssprop --umb-login-align-items - The align-items of the main wrapper (default: unset)
 * @cssprop --umb-login-button-border-radius - The border-radius of the buttons (default: 45px)
 * @cssprop --umb-login-curves-color - The color of the curves (default: #f5c1bc)
 * @cssprop --umb-login-curves-display - The display of the curves (default: inline)
 * @cssprop --umb-logo-width - The width of the logo (default: auto)
 * @cssprop --umb-logo-height - The height of the logo (default: 55px)
 * @cssprop --umb-logo-top - The top position of the logo (default: 24px)
 * @cssprop --umb-logo-left - The left position of the logo (default: 24px)
 * @cssprop --umb-logo-display - The display of the logo (default: block)
 */
@customElement('umb-auth-layout')
export class UmbAuthLayoutElement extends UmbLitElement {
	@property({ attribute: 'background-image' })
	backgroundImage?: string;

	@property({ attribute: 'logo-image' })
	logoImage?: string;

	@property({ attribute: 'logo-image-alternative' })
	logoImageAlternative?: string;

	protected updated(_changedProperties: PropertyValueMap<any> | Map<PropertyKey, unknown>): void {
		super.updated(_changedProperties);

		if (_changedProperties.has<keyof this>('backgroundImage')) {
			this.style.setProperty('--logo-alternative-display', this.backgroundImage ? 'none' : 'unset');
			this.style.setProperty('--image', `url('${this.backgroundImage}') no-repeat center center/cover`);
		}
	}

	// The host page sets data-umb-color-scheme from the theme picked in the backoffice; unset means light.
	#darkSchemeMedia() {
		switch (document.documentElement.dataset.umbColorScheme) {
			case 'dark':
				return 'all';
			case 'auto':
				return '(prefers-color-scheme: dark)';
			default:
				return 'not all';
		}
	}

	#renderImageContainer() {
		if (!this.backgroundImage) return nothing;

		return html`
			<div id="image-container">
				<div id="image">
					<svg
						id="curve-top"
						width="1746"
						height="1374"
						viewBox="0 0 1746 1374"
						fill="none"
						xmlns="http://www.w3.org/2000/svg">
						<path d="M8 1C61.5 722.5 206.5 1366.5 1745.5 1366.5" stroke="currentColor" stroke-width="15" />
					</svg>
					<svg
						id="curve-bottom"
						width="1364"
						height="552"
						viewBox="0 0 1364 552"
						fill="none"
						xmlns="http://www.w3.org/2000/svg">
						<path d="M1 8C387 24 1109 11 1357 548" stroke="currentColor" stroke-width="15" />
					</svg>

					${when(
						this.logoImage,
						(logoImage) => html`<img id="logo-on-image" src=${logoImage} alt="logo" aria-hidden="true" />`
					)}
				</div>
			</div>
		`;
	}

	#renderContent() {
		return html`
			<div id="content-container">
				<div id="content">
					<slot></slot>
				</div>
			</div>
		`;
	}

	render() {
		return html`
			<div id=${this.backgroundImage ? 'main' : 'main-no-image'}>
				${this.#renderImageContainer()} ${this.#renderContent()}
			</div>
			${when(
				this.logoImageAlternative,
				(logoImageAlternative) =>
					html`<picture>
						${when(
							this.logoImage,
							(logoImage) => html`<source media=${this.#darkSchemeMedia()} srcset=${logoImage} />`
						)}
						<img id="logo-on-background" src=${logoImageAlternative} alt="logo" aria-hidden="true" />
					</picture>`
			)}
		`;
	}

	static styles: CSSResultGroup = [
		css`
			:host {
				/* Resolved here from the theme, then applied below on #main so the overrides don't reference themselves. */
				--primary-color: var(--umb-login-primary-color, var(--uui-color-default));
				--uui-button-border-radius: var(--umb-login-button-border-radius, 45px);
				--uui-button-height: 42px;
				--uui-select-height: 38px;

				--input-height: 40px;
				--header-font-size: var(--umb-login-header-font-size, 3rem);
				--header-secondary-font-size: var(--umb-login-header-secondary-font-size, 2.4rem);
				--curves-color: var(--umb-login-curves-color, #f5c1bc);
				--curves-display: var(--umb-login-curves-display, inline);

				display: block;
				background: var(--umb-login-background, var(--uui-color-background));
				color: var(--umb-login-text-color, var(--uui-color-text));
			}

			#main-no-image,
			#main {
				--uui-color-interactive: var(--primary-color);
				--uui-color-default: var(--primary-color);
				max-width: 1920px;
				display: flex;
				justify-content: center;
				height: 100vh;
				padding: 8px;
				box-sizing: border-box;
				margin: 0 auto;
			}

			#image-container {
				display: var(--umb-login-image-display, none);
				width: 100%;
			}

			#content-container {
				background: var(--umb-login-content-background, none);
				display: var(--umb-login-content-display, flex);
				width: var(--umb-login-content-width, 100%);
				height: var(--umb-login-content-height, 100%);
				box-sizing: border-box;
				overflow: auto;
				border-radius: var(--umb-login-content-border-radius, 0);
			}

			#content {
				max-width: 360px;
				margin: auto;
				width: 100%;
			}

			#image {
				background: var(--umb-login-image, var(--image));
				width: 100%;
				height: 100%;
				border-radius: var(--umb-login-image-border-radius, 38px);
				position: relative;
				overflow: hidden;
				color: var(--curves-color);
			}

			#image svg {
				position: absolute;
				width: 45%;
				height: fit-content;
				display: var(--curves-display);
			}

			#curve-top {
				top: -9%;
				right: -9%;
			}

			#curve-bottom {
				bottom: -0.5%;
				left: -0.1%;
			}

			#logo-on-image,
			#logo-on-background {
				position: absolute;
				display: var(--umb-logo-display, block);
				top: var(--umb-logo-top, 24px);
				left: var(--umb-logo-left, 24px);
				width: var(--umb-logo-width, auto);
				height: var(--umb-logo-height, 55px);
			}

			@media only screen and (min-width: 900px) {
				:host {
					--header-font-size: var(--umb-login-header-font-size-large, 4rem);
				}

				#main {
					padding: 32px;
					padding-right: 0;
					align-items: var(--umb-login-align-items, unset);
				}

				#image-container {
					display: var(--umb-login-image-display, block);
				}

				#content-container {
					display: var(--umb-login-content-display, flex);
					padding: 16px;
				}

				#logo-on-background {
					display: var(--logo-alternative-display);
				}
			}
		`,
	];
}

declare global {
	interface HTMLElementTagNameMap {
		'umb-auth-layout': UmbAuthLayoutElement;
	}
}
