import { UmbMemberGroupCollectionRepository } from '../../collection/index.js';
import type { UmbMemberGroupCollectionItemModel } from '../../collection/types.js';
import type {
	UmbMemberGroupPickerModalValue,
	UmbMemberGroupPickerModalData,
} from './member-group-picker-modal.token.js';
import type { PropertyValueMap } from '@umbraco-cms/backoffice/external/lit';
import { css, customElement, html, nothing, repeat, state, when } from '@umbraco-cms/backoffice/external/lit';
import { UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';
import { UmbDeprecation, UmbPaginationManager, UmbSelectionManager } from '@umbraco-cms/backoffice/utils';
import type { UUIPaginationEvent } from '@umbraco-cms/backoffice/external/uui';
import { UmbApiError, UmbCancelError } from '@umbraco-cms/backoffice/resources';

const PAGE_SIZE = 50;

@customElement('umb-member-group-picker-modal')
export class UmbMemberGroupPickerModalElement extends UmbModalBaseElement<
	UmbMemberGroupPickerModalData,
	UmbMemberGroupPickerModalValue
> {
	@state()
	private _memberGroups: Array<UmbMemberGroupCollectionItemModel> = [];

	@state()
	private _currentPage: number = 1;

	@state()
	private _totalPages: number = 1;

	@state()
	private _loadError?: Error;

	#collectionRepository = new UmbMemberGroupCollectionRepository(this);
	#selectionManager = new UmbSelectionManager(this);
	#pagination = new UmbPaginationManager();

	override connectedCallback(): void {
		super.connectedCallback();
		this.#pagination.setPageSize(PAGE_SIZE);
		this.#selectionManager.setSelectable(true);
		this.#selectionManager.setMultiple(this.data?.multiple ?? false);
		this.#selectionManager.setSelection(this.value?.selection ?? []);
	}

	protected override willUpdate(_changedProperties: PropertyValueMap<any> | Map<PropertyKey, unknown>) {
		super.willUpdate(_changedProperties);

		// eslint-disable-next-line @typescript-eslint/no-deprecated
		if (_changedProperties.has('data') && this.data?.filter) {
			new UmbDeprecation({
				deprecated: 'The `filter` option of UmbMemberGroupPickerModalData',
				removeInVersion: '21.0.0',
				solution: 'Use `pickableFilter` to prevent member groups from being picked instead.',
			}).warn();
		}
	}

	override firstUpdated() {
		this.#loadMemberGroups();
	}

	async #loadMemberGroups() {
		const skip = this.#pagination.getSkip();
		const { data, error } = await this.#collectionRepository.requestCollection({ skip, take: PAGE_SIZE });
		this._memberGroups = data?.items ?? [];
		this._loadError = UmbCancelError.isUmbCancelError(error) ? undefined : error;
		this.#pagination.setTotalItems(data?.total ?? 0);
		this._currentPage = this.#pagination.getCurrentPageNumber();
		this._totalPages = this.#pagination.getTotalPages();
	}

	#onPageChange(event: UUIPaginationEvent) {
		event.stopPropagation();
		this.#pagination.setCurrentPageNumber(event.target.current);
		this.#loadMemberGroups();
	}

	get #filteredMemberGroups() {
		// eslint-disable-next-line @typescript-eslint/no-deprecated
		if (this.data?.filter) {
			// eslint-disable-next-line @typescript-eslint/no-deprecated
			return this._memberGroups.filter(this.data.filter as any);
		} else {
			return this._memberGroups;
		}
	}

	#isPickable(item: UmbMemberGroupCollectionItemModel) {
		return this.data?.pickableFilter?.(item as any) ?? true;
	}

	#submit() {
		this.value = { selection: this.#selectionManager.getSelection() };
		this.modalContext?.submit();
	}

	#close() {
		this.modalContext?.reject();
	}

	#renderLoadError() {
		if (!this._loadError) return nothing;
		const forbidden = UmbApiError.isUmbApiError(this._loadError) && this._loadError.status === 403;
		return html`<p>${this.localize.term(forbidden ? 'picker_loadForbiddenMessage' : 'picker_loadErrorMessage')}</p>`;
	}

	override render() {
		return html`
			<umb-body-layout headline=${this.localize.term('defaultdialogs_chooseMemberGroup')}>
				<uui-box>
					${this.#renderLoadError()}
					${repeat(
						this.#filteredMemberGroups,
						(item) => item.unique,
						(item) => html`
							<uui-menu-item
								label=${item.name ?? ''}
								?selectable=${this.#isPickable(item)}
								?disabled=${!this.#isPickable(item)}
								@selected=${() => this.#selectionManager.select(item.unique)}
								@deselected=${() => this.#selectionManager.deselect(item.unique)}
								?selected=${this.#selectionManager.isSelected(item.unique)}>
								<uui-icon slot="icon" name="icon-users"></uui-icon>
							</uui-menu-item>
						`,
					)}
				</uui-box>
				${when(
					this._totalPages > 1,
					() =>
						html` <uui-pagination
							.current=${this._currentPage}
							.total=${this._totalPages}
							firstlabel=${this.localize.term('general_first')}
							previouslabel=${this.localize.term('general_previous')}
							nextlabel=${this.localize.term('general_next')}
							lastlabel=${this.localize.term('general_last')}
							@change=${this.#onPageChange}></uui-pagination>`,
				)}
				<div slot="actions">
					<uui-button label=${this.localize.term('general_close')} @click=${this.#close}></uui-button>
					<uui-button
						label=${this.localize.term('general_choose')}
						look="primary"
						color="positive"
						@click=${this.#submit}></uui-button>
				</div>
			</umb-body-layout>
		`;
	}

	static override styles = [
		css`
			uui-pagination {
				margin-top: var(--uui-size-layout-1);
			}
		`,
	];
}

export default UmbMemberGroupPickerModalElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-member-group-picker-modal': UmbMemberGroupPickerModalElement;
	}
}
