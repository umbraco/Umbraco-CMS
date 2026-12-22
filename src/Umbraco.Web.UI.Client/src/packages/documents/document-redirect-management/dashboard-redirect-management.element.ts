import {
	css,
	customElement,
	html,
	nothing,
	property,
	query,
	repeat,
	state,
	when,
} from '@umbraco-cms/backoffice/external/lit';
import { umbConfirmModal, umbInfoModal } from '@umbraco-cms/backoffice/modal';
import { UmbDocumentRedirectManagementRepository } from '@umbraco-cms/backoffice/document';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import type { UmbDocumentRedirectUrlModel } from '@umbraco-cms/backoffice/document';
import type { UUIButtonState, UUIPaginationElement, UUIPaginationEvent } from '@umbraco-cms/backoffice/external/uui';

// The value the server sends for content it cannot build a URL for (Constants.Routing.Unroutable).
const UMB_UNROUTABLE_URL = '#';

@customElement('umb-dashboard-redirect-management')
export class UmbDashboardRedirectManagementElement extends UmbLitElement {
	#repository = new UmbDocumentRedirectManagementRepository(this);

	@state()
	private _buttonState: UUIButtonState;

	@state()
	private _redirectData?: Array<UmbDocumentRedirectUrlModel>;

	@state()
	private _total = 0;

	@state()
	private _trackerEnabled = true;

	@state()
	private _filter?: string;

	@state()
	private _loading = true;

	@property({ type: Number, attribute: 'items-per-page' })
	itemsPerPage = 20;

	@property({ type: Number })
	page = 1;

	@query('#search')
	private _search!: HTMLInputElement;

	@query('uui-pagination')
	private _pagination?: UUIPaginationElement;

	override connectedCallback() {
		super.connectedCallback();
		this.#getTrackerStatus();
		this.#getRedirectData();
	}

	async #getTrackerStatus() {
		const { data } = await this.#repository.requestStatus();
		if (data) this._trackerEnabled = data.enabled;
	}

	async #getRedirectData(): Promise<boolean> {
		const skip = this.page * this.itemsPerPage - this.itemsPerPage;
		const { data } = await this.#repository.requestRedirects({
			filter: this._filter,
			take: this.itemsPerPage,
			skip,
		});
		this._loading = false;
		if (!data) return false;

		this._total = data.total;
		this._redirectData = data.items;
		return true;
	}

	#onPageChange(event: UUIPaginationEvent) {
		if (this.page === event.target.current) return;
		this.page = event.target.current;
		this.#getRedirectData();
	}

	async #onRequestDelete(data: UmbDocumentRedirectUrlModel) {
		if (!data.unique) return;

		await umbConfirmModal(this, {
			headline: '#general_delete',
			content: html`
				<p>${this.localize.term('redirectUrls_redirectRemoveWarning')}</p>
				<p>
					${this.localize.term('redirectUrls_originalUrl')}: <strong>${data.originalUrl}</strong><br />
					${this.localize.term('redirectUrls_redirectedTo')}: <strong>${data.destinationUrl}</strong>
				</p>
			`,
			color: 'danger',
			confirmLabel: '#general_delete',
		});

		this.#redirectDelete(data.unique);
	}
	async #redirectDelete(unique: string) {
		const { error } = await this.#repository.delete(unique);
		if (error) return;

		await this.#getRedirectData();
	}

	#onKeypress(e: KeyboardEvent) {
		if (e.key === 'Enter') this.#onSearch();
	}

	async #onSearch() {
		const filter = this._search?.value.trim();
		this._filter = filter || undefined;
		if (this._pagination) this._pagination.current = 1;
		this.page = 1;

		this._buttonState = 'waiting';
		this._buttonState = (await this.#getRedirectData()) ? 'success' : 'failed';
	}

	async #showTrackerInfo() {
		const isEnabled = this._trackerEnabled;
		await umbInfoModal(this, {
			headline: isEnabled ? '#redirectUrls_disableUrlTracker' : '#redirectUrls_enableUrlTracker',
			content: html`
				<p>
					${this.localize.term(
						isEnabled ? 'redirectUrls_disableUrlTrackerInstruction' : 'redirectUrls_enableUrlTrackerInstruction',
					)}
				</p>
				<p><code>Umbraco:CMS:WebRouting:DisableRedirectUrlTracking</code></p>
			`,
		}).catch(() => undefined);
	}

	override render() {
		return html`
			<div id="redirect-actions">
				${when(
					this._trackerEnabled,
					() => html`
						<div id="search-wrapper">
							<uui-input
								id="search"
								name="redirect-search"
								label=${this.localize.term('redirectUrls_originalUrl')}
								placeholder=${this.localize.term('redirectUrls_originalUrl')}
								@keypress=${this.#onKeypress}></uui-input>
							<uui-button
								look="outline"
								label=${this.localize.term('general_search')}
								@click=${this.#onSearch}
								.state=${this._buttonState}></uui-button>
						</div>
					`,
					() => html`<div></div>`,
				)}
				<uui-button
					id="tracker-status"
					compact
					label=${this.localize.term(
						this._trackerEnabled ? 'redirectUrls_urlTrackerEnabled' : 'redirectUrls_urlTrackerDisabled',
					)}
					@click=${this.#showTrackerInfo}>
					<uui-tag color="default">
						<uui-icon name="icon-info"></uui-icon>
						<umb-localize
							key=${this._trackerEnabled
								? 'redirectUrls_urlTrackerEnabled'
								: 'redirectUrls_urlTrackerDisabled'}></umb-localize>
					</uui-tag>
				</uui-button>
			</div>
			${this.#renderContent()} ${this.#renderPagination()}
		`;
	}

	#renderContent() {
		if (this._loading) return html`<uui-loader></uui-loader>`;

		if (!this._redirectData?.length) {
			return this._filter !== undefined ? this.#renderZeroResults() : this.#renderNoRedirects();
		}

		return html`
			<uui-box id="redirect-wrapper">
				${when(!this._trackerEnabled, () => html`<div id="grey-out"></div>`)} ${this.#renderTable()}
			</uui-box>
		`;
	}

	#renderZeroResults() {
		return html`
			<uui-box>
				<strong>${this.localize.term('redirectUrls_noRedirectsForSearch')}</strong>
				<p>${this.localize.term('redirectUrls_noRedirectsForSearchDescription')}</p>
			</uui-box>
		`;
	}

	#renderNoRedirects() {
		return html`
			<uui-box>
				<strong>${this.localize.term('redirectUrls_noRedirects')}</strong>
				<p>${this.localize.term('redirectUrls_noRedirectsDescription')}</p>
			</uui-box>
		`;
	}

	#renderTable() {
		return html`
			<uui-table>
				<uui-table-head>
					<uui-table-head-cell style="width:10%;">${this.localize.term('redirectUrls_culture')}</uui-table-head-cell>
					<uui-table-head-cell>${this.localize.term('redirectUrls_originalUrl')}</uui-table-head-cell>
					<uui-table-head-cell style="width:10%;" aria-hidden="true"></uui-table-head-cell>
					<uui-table-head-cell>${this.localize.term('redirectUrls_redirectedTo')}</uui-table-head-cell>
					<uui-table-head-cell style="width:15%;">${this.localize.term('content_createDate')}</uui-table-head-cell>
					<uui-table-head-cell style="width:10%;">${this.localize.term('general_actions')}</uui-table-head-cell>
				</uui-table-head>
				${this.#renderTableData()}
			</uui-table>
		`;
	}

	#renderTableData() {
		if (!this._redirectData?.length) return nothing;
		return html`
			${repeat(
				this._redirectData,
				(data) => data.unique,
				(data) => html`
					<uui-table-row>
						<uui-table-cell>${data.culture || '*'}</uui-table-cell>
						<uui-table-cell>${this.#renderUrl(data.originalUrl)}</uui-table-cell>
						<uui-table-cell aria-hidden="true">
							<uui-icon name="icon-arrow-forward"></uui-icon>
						</uui-table-cell>
						<uui-table-cell>${this.#renderUrl(data.destinationUrl)}</uui-table-cell>
						<uui-table-cell>
							<umb-localize-date .date=${data.created}></umb-localize-date>
						</uui-table-cell>
						<uui-table-cell>
							<uui-action-bar>
								<uui-button
									label=${this.localize.term('general_delete')}
									look="secondary"
									.disabled=${!this._trackerEnabled}
									@click=${() => this.#onRequestDelete(data)}>
									<uui-icon name="delete"></uui-icon>
								</uui-button>
							</uui-action-bar>
						</uui-table-cell>
					</uui-table-row>
				`,
			)}
		`;
	}

	// The configured UrlProviderMode can make every URL absolute, which crowds out the part of the
	// URL that differs. Only the host the backoffice itself is served from is redundant, so trim
	// that one and leave any other host visible - on a multi-domain install it is what tells two
	// otherwise identical paths apart. The link itself keeps the full URL.
	#renderUrl(url: string) {
		if (!url || url === UMB_UNROUTABLE_URL) return html`<span>${url}</span>`;

		const display = url.startsWith(window.location.origin) ? url.slice(window.location.origin.length) || '/' : url;

		return html`
			<a href=${url} title=${url} target="_blank" rel="noopener noreferrer">
				<span>${display}</span>
			</a>
		`;
	}

	#renderPagination() {
		if (!this._total) return nothing;

		const totalPages = Math.ceil(this._total / this.itemsPerPage);
		if (totalPages <= 1) return nothing;

		return html`
			<div class="pagination">
				<uui-pagination
					.total=${totalPages}
					firstlabel=${this.localize.term('general_first')}
					previouslabel=${this.localize.term('general_previous')}
					nextlabel=${this.localize.term('general_next')}
					lastlabel=${this.localize.term('general_last')}
					@change=${this.#onPageChange}></uui-pagination>
			</div>
		`;
	}

	static override styles = [
		UmbTextStyles,
		css`
			:host {
				display: flex;
				flex-direction: column;
				gap: var(--uui-size-4);
				padding: var(--uui-size-layout-1);
			}

			#redirect-actions {
				display: flex;
				justify-content: space-between;
			}

			#tracker-status {
				--uui-button-background-color: transparent;
				--uui-button-background-color-hover: transparent;
			}

			uui-tag {
				display: inline-flex;
				align-items: center;
				gap: var(--uui-size-1);
				text-wrap: nowrap;
				background-color: transparent;
				color: var(--uui-color-text);
			}

			#search-wrapper {
				display: flex;
				gap: var(--uui-size-4);
			}

			#redirect-wrapper {
				--uui-box-default-padding: 0;

				position: relative;
				display: block;

				#grey-out {
					position: absolute;
					inset: 0;
					background-color: var(--uui-color-surface-alt);
					opacity: 0.7;
					z-index: 1;
				}
			}

			.pagination {
				display: flex;
				justify-content: center;
				margin-top: var(--uui-size-space-5);
			}

			uui-table-cell a:has(span, uui-icon) {
				display: inline-flex;
				align-items: center;
				gap: var(--uui-size-2);
			}
		`,
	];
}

export default UmbDashboardRedirectManagementElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-dashboard-redirect-management': UmbDashboardRedirectManagementElement;
	}
}
