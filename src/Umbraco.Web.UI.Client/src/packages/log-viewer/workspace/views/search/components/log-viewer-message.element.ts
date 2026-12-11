import { css, customElement, html, property, query, state, when } from '@umbraco-cms/backoffice/external/lit';
import { query as getQuery, toQueryString } from '@umbraco-cms/backoffice/router';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import type { LogLevelModel, LogMessagePropertyPresentationModel } from '@umbraco-cms/backoffice/external/backend-api';
import type { PropertyValueMap } from '@umbraco-cms/backoffice/external/lit';
import type { UUICopyTextEvent } from '@umbraco-cms/backoffice/external/uui';

//TODO: check how to display EventId field in the message properties
@customElement('umb-log-viewer-message')
export class UmbLogViewerMessageElement extends UmbLitElement {
	@query('details')
	details!: HTMLDetailsElement;

	@property()
	timestamp = '';

	@state()
	date?: Date;

	@property()
	level: LogLevelModel | '' = '';

	@property()
	messageTemplate = '';

	@property()
	renderedMessage = '';

	@property({ attribute: false })
	properties: Array<LogMessagePropertyPresentationModel> = [];

	@property({ type: Boolean })
	open = false;

	@property()
	exception = '';

	override willUpdate(changedProperties: Map<string | number | symbol, unknown>) {
		if (changedProperties.has('timestamp')) {
			this.date = new Date(this.timestamp);
		}
	}

	protected override updated(_changedProperties: PropertyValueMap<any> | Map<PropertyKey, unknown>): void {
		if (_changedProperties.has('open')) {
			if (this.open) {
				this.details.setAttribute('open', 'true');
			} else {
				this.details.removeAttribute('open');
			}
		}
	}

	private _getSearchMenuData() {
		return [
			{
				label: this.localize.term('logViewer_searchWithGoogle'),
				title: this.localize.term('logViewer_searchThisMessageWithGoogle'),
				href: () => `https://www.google.com/search?q=${this.renderedMessage}`,
				icon: 'icon-google',
			},
			{
				label: this.localize.term('logViewer_searchWithBing'),
				title: this.localize.term('logViewer_searchThisMessageWithBing'),
				href: () => `https://www.bing.com/search?q=${this.renderedMessage}`,
				icon: 'icon-search',
			},
			{
				label: this.localize.term('logViewer_searchOurUmbraco'),
				title: this.localize.term('logViewer_searchThisMessageOnOurUmbracoForumsAndDocs'),
				href: () => `https://forum.umbraco.com/search?q=${this.renderedMessage}`,
				icon: 'icon-umbraco',
			},
			{
				label: this.localize.term('logViewer_searchUmbracoDocs'),
				title: this.localize.term('logViewer_searchThisMessageInUmbracoDocs'),
				href: () => `https://docs.umbraco.com/?q=${this.renderedMessage}`,
				icon: 'icon-book-alt',
			},
			{
				label: this.localize.term('logViewer_searchOurUmbracoWithGoogle'),
				title: this.localize.term('logViewer_searchOurUmbracoForumsUsingGoogle'),
				href: () => `https://www.google.com/search?q=site:forum.umbraco.com%20${this.renderedMessage}`,
				icon: 'icon-google',
			},
			{
				label: this.localize.term('logViewer_searchUmbracoSource'),
				title: this.localize.term('logViewer_searchWithinUmbracoSourceCodeOnGithub'),
				href: () =>
					`https://github.com/umbraco/Umbraco-CMS/search?q=${
						this.properties.find((property) => property.name === 'SourceContext')?.value
					}`,
				icon: 'icon-github',
			},
			{
				label: this.localize.term('logViewer_searchUmbracoIssues'),
				title: this.localize.term('logViewer_searchUmbracoIssuesOnGithub'),
				href: () =>
					`https://github.com/umbraco/Umbraco-CMS/issues?q=${
						this.properties.find((property) => property.name === 'SourceContext')?.value
					}`,
				icon: 'icon-github',
			},
		];
	}

	private _propertiesWithSearchMenu: Array<string> = ['HttpRequestNumber', 'SourceContext', 'MachineName'];

	private _findLogsWithProperty({ name, value }: LogMessagePropertyPresentationModel) {
		if (!name) return '';

		let query = getQuery();
		let sanitizedValue = value ?? '';

		if (isNaN(+(value ?? ''))) {
			sanitizedValue = "'" + value + "'";
		}

		query = {
			...query,
			lq: `${name}=${sanitizedValue}`,
		};

		const queryString = toQueryString(query);

		return queryString;
	}

	#onCopying(event: UUICopyTextEvent) {
		event.text = this.#getCopyText();
	}

	#getCopyText() {
		const lines = [
			`Timestamp: ${this.date?.toISOString() ?? this.timestamp}`,
			`Level: ${this.level}`,
			`Message: ${this.renderedMessage}`,
		];

		if (this.exception) {
			lines.push('', 'Exception:', this.exception);
		}

		if (this.properties.length) {
			lines.push('', 'Properties:', ...this.properties.map((property) => `${property.name}: ${property.value ?? ''}`));
		}

		return lines.join('\n');
	}

	#setOpen(event: Event) {
		this.open = (event.target as HTMLDetailsElement).open;
	}

	override render() {
		return html`
			<details @open=${this.#setOpen}>
				<summary>
					<div id="timestamp">${this.date?.toLocaleString(this.localize.lang())}</div>
					<div id="level">
						<umb-log-viewer-level-tag .level=${this.level ? this.level : 'Information'}></umb-log-viewer-level-tag>
					</div>
					<div id="machine">
						<bdi>${this.properties.find((property) => property.name === 'MachineName')?.value}</bdi>
					</div>
					<div id="message">
						<uui-scroll-container><bdi>${this.renderedMessage}</bdi></uui-scroll-container>
					</div>
				</summary>
				${this.exception ? html`<pre id="exception" dir="ltr">${this.exception}</pre>` : ''}
				<ul id="properties-list">
					<li class="property">
						<div class="property-name"><umb-localize key="logViewer_timestamp">Timestamp</umb-localize></div>
						<div class="property-value">${this.date?.toLocaleString(this.localize.lang())}</div>
					</li>
					<li class="property">
						<div class="property-name"><bdi dir="ltr">@MessageTemplate</bdi></div>
						<div class="property-value"><bdi>${this.messageTemplate}</bdi></div>
					</li>
					${this.properties.map(
						(property) =>
							html`<li class="property">
								<div class="property-name"><bdi dir="ltr">${property.name}:</bdi></div>
								<div class="property-value">
									<bdi>${property.value}</bdi>
									${this._propertiesWithSearchMenu.includes(property.name ?? '')
										? html`<uui-button
												compact
												look="secondary"
												label=${this.localize.term('logViewer_findLogsWith', property.name ?? '')}
												title=${this.localize.term('logViewer_findLogsWith', property.name ?? '')}
												href=${`section/settings/workspace/logviewer/view/search/?${this._findLogsWithProperty(
													property,
												)}`}>
												<uui-icon name="icon-search"></uui-icon>
											</uui-button>`
										: ''}
								</div>
							</li>`,
					)}
				</ul>
				<umb-dropdown
					look="secondary"
					placement="bottom-start"
					id="search-button"
					label=${this.localize.term('general_search')}>
					<span slot="label"
						><uui-icon name="icon-search"></uui-icon> <umb-localize key="general_search">Search</umb-localize></span
					>
					${this._getSearchMenuData().map(
						(menuItem) => html`
							<uui-menu-item
								class="search-item"
								href=${menuItem.href()}
								target="_blank"
								label=${menuItem.label}
								title=${menuItem.title}>
								${when(
									menuItem.icon,
									(icon) => html`<uui-icon slot="icon" name=${icon}></uui-icon>`,
									() => html`<uui-icon slot="icon" name="icon-search"></uui-icon>`,
								)}
							</uui-menu-item>
						`,
					)}
				</umb-dropdown>
				<uui-button-copy-text
					id="copy-button"
					look="secondary"
					label=${this.localize.term('general_copy')}
					@copying=${this.#onCopying}>
					<umb-localize key="general_copy">Copy</umb-localize>
				</uui-button-copy-text>
			</details>
		`;
	}

	static override readonly styles = [
		UmbTextStyles,
		css`
			:host > details {
				border-top: 1px solid var(--uui-color-border);
			}

			:host(:last-child) > details {
				border-bottom: 1px solid var(--uui-color-border);
			}

			summary {
				display: flex;
			}

			details[open] {
				margin-bottom: var(--uui-size-space-3);
			}

			summary:hover {
				background-color: var(--uui-color-surface-emphasis);
				color: var(--uui-color-interactive-emphasis);
			}

			#properties-list {
				padding: 0;
				list-style: none;
			}

			.property {
				padding: 10px 20px;
				display: flex;
				border-top: 1px solid var(--uui-color-border);
			}

			.property:first-child {
				border-top: transparent;
			}

			#properties-list,
			pre {
				margin: 0 var(--uui-size-layout-1);
				border: 1px solid var(--uui-color-border);
				border-radius: var(--uui-border-radius);
				background-color: var(--uui-color-background);
				margin-bottom: var(--uui-size-space-3);
			}

			pre {
				border-left: 4px solid #d42054;
				display: block;
				font-family:
					Lato,
					Helvetica Neue,
					Helvetica,
					Arial,
					sans-serif;
				line-height: 20px;
				overflow-x: auto;
				padding: 9.5px;
				white-space: pre-wrap;
			}

			summary > div {
				box-sizing: border-box;
				padding: 10px 20px;
				display: flex;
				align-items: center;
			}

			#timestamp {
				flex: 1 0 14ch;
			}

			#level,
			#machine {
				flex: 1 0 14ch;
			}

			uui-menu-item {
				--uui-menu-item-flat-structure: 1;
			}

			#message {
				flex: 6 0 14ch;
				word-break: break-all;
			}
			#search-button {
				margin-inline-start: var(--uui-size-layout-1);
			}

			#copy-button {
				margin-inline-start: var(--uui-size-space-2);
			}

			.property-name,
			.property-value {
				display: flex;
				align-items: center;
			}

			.property-name {
				font-weight: 600;
				flex: 1 1 20ch;
			}

			.property-value {
				flex: 3 0 20ch;
			}

			.search-item {
				width: 100%;
			}
		`,
	];
}

declare global {
	interface HTMLElementTagNameMap {
		'umb-log-viewer-message': UmbLogViewerMessageElement;
	}
}
