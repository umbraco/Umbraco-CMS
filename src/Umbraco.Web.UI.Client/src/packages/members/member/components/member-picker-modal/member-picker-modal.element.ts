import { UmbMemberCollectionRepository } from '../../collection/index.js';
import { UMB_MEMBER_ENTITY_TYPE } from '../../constants.js';
import { type UmbMemberDetailModel } from '../../types.js';
import type { UmbMemberPickerModalValue, UmbMemberPickerModalData } from './member-picker-modal.token.js';
import type { PropertyValueMap } from '@umbraco-cms/backoffice/external/lit';
import { customElement, html, nothing, repeat, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import { UmbCollectionItemPickerContext } from '@umbraco-cms/backoffice/collection';
import { UmbDeprecation } from '@umbraco-cms/backoffice/utils';
import { UmbApiError, UmbCancelError } from '@umbraco-cms/backoffice/resources';

/**
 * @deprecated Deprecated since v17. `UMB_MEMBER_PICKER_MODAL` opens the collection item picker on the member collection instead. Scheduled for removal in Umbraco 21.
 */
@customElement('umb-member-picker-modal')
export class UmbMemberPickerModalElement extends UmbModalBaseElement<
	UmbMemberPickerModalData,
	UmbMemberPickerModalValue
> {
	@state()
	private _members: Array<UmbMemberDetailModel> = [];

	@state()
	private _searchQuery?: string;

	@state()
	private _loadError?: Error;

	@state()
	private _selectableFilter: (item: UmbMemberDetailModel) => boolean = () => true;

	#collectionRepository = new UmbMemberCollectionRepository(this);
	#pickerContext = new UmbCollectionItemPickerContext(this);

	constructor() {
		super();

		new UmbDeprecation({
			deprecated: 'The member picker modal (Umb.Modal.MemberPicker, umb-member-picker-modal).',
			removeInVersion: '21.0.0',
			solution:
				'Open UMB_MEMBER_PICKER_MODAL, which uses the collection item picker (Umb.Modal.CollectionItemPicker) with the member collection.',
		}).warn();

		this.observe(
			this.#pickerContext.selection.selection,
			(selection) => {
				this.updateValue({ selection });
				this.requestUpdate();
			},
			null,
		);

		this.observe(
			this.#pickerContext.search.query,
			(query) => {
				this._searchQuery = query?.query;
			},
			null,
		);
	}

	protected override willUpdate(_changedProperties: PropertyValueMap<any> | Map<PropertyKey, unknown>) {
		super.willUpdate(_changedProperties);

		// eslint-disable-next-line @typescript-eslint/no-deprecated
		if (_changedProperties.has('data') && this.data?.filter) {
			new UmbDeprecation({
				deprecated: 'The `filter` option of UmbMemberPickerModalData',
				removeInVersion: '21.0.0',
				solution: 'Use `pickableFilter` to prevent members from being picked instead.',
			}).warn();
		}
	}

	protected override async updated(_changedProperties: PropertyValueMap<any> | Map<PropertyKey, unknown>) {
		super.updated(_changedProperties);

		if (_changedProperties.has('data')) {
			this.#pickerContext.selection.setMultiple(this.data?.multiple ?? false);

			if (this.data?.pickableFilter) {
				this._selectableFilter = this.data?.pickableFilter;
			}

			if (this.data?.search) {
				this.#pickerContext.search.updateConfig({
					...this.data.search,
				});

				const searchQueryParams = this.data.search.queryParams;
				if (searchQueryParams) {
					// eslint-disable-next-line @typescript-eslint/ban-ts-comment
					//@ts-ignore - TODO wire up types
					this.#pickerContext.search.setQuery(searchQueryParams);
				}
			}
		}

		if (_changedProperties.has('value')) {
			this.#pickerContext.selection.setSelection(this.value?.selection);
		}
	}

	override async firstUpdated() {
		const { data, error } = await this.#collectionRepository.requestCollection({});
		this._members = data?.items ?? [];
		this._loadError = UmbCancelError.isUmbCancelError(error) ? undefined : error;
	}

	get #filteredMembers() {
		// eslint-disable-next-line @typescript-eslint/no-deprecated
		if (this.data?.filter) {
			// eslint-disable-next-line @typescript-eslint/no-deprecated
			return this._members.filter(this.data.filter);
		} else {
			return this._members;
		}
	}

	override render() {
		return html`
			<umb-body-layout headline=${this.localize.term('defaultdialogs_selectMembers')}>
				<uui-box>${this._loadError ? this.#renderLoadError(this._loadError) : this.#renderPicker()}</uui-box>
				${this.#renderActions()}
			</umb-body-layout>
		`;
	}

	// The search queries the same members, so it would fail the same way.
	#renderLoadError(error: Error) {
		const forbidden = UmbApiError.isUmbApiError(error) && error.status === 403;
		return html`<p>${this.localize.term(forbidden ? 'picker_loadForbiddenMessage' : 'picker_loadErrorMessage')}</p>`;
	}

	#renderPicker() {
		return html`
			<umb-picker-search-field .alias=${UMB_MEMBER_ENTITY_TYPE}></umb-picker-search-field>
			<umb-picker-search-result .pickableFilter=${this.data?.search?.pickableFilter}></umb-picker-search-result>
			${this.#renderItems()}
		`;
	}

	#renderItems() {
		if (this._searchQuery) {
			return nothing;
		}

		return html`
			${repeat(
				this.#filteredMembers,
				(item) => item.unique,
				(item) => this.#renderMemberItem(item),
			)}
		`;
	}

	#renderMemberItem(item: UmbMemberDetailModel) {
		const selectable = this._selectableFilter(item);

		return html`
			<uui-menu-item
				label=${item.variants[0].name ?? ''}
				?selectable=${selectable}
				?disabled=${!selectable}
				@selected=${() => this.#pickerContext.selection.select(item.unique)}
				@deselected=${() => this.#pickerContext.selection.deselect(item.unique)}
				?selected=${this.#pickerContext.selection.isSelected(item.unique)}>
				<umb-icon slot="icon" name=${item.memberType.icon || 'icon-user'}></umb-icon>
			</uui-menu-item>
		`;
	}

	#renderActions() {
		return html`
			<div slot="actions">
				<uui-button
					label=${this.localize.term('general_cancel')}
					@click=${() => this.modalContext?.reject()}></uui-button>
				<uui-button
					color="positive"
					look="primary"
					label=${this.localize.term('general_choose')}
					@click=${() => this.modalContext?.submit()}></uui-button>
			</div>
		`;
	}

	static override styles = [UmbTextStyles];
}

export default UmbMemberPickerModalElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-member-picker-modal': UmbMemberPickerModalElement;
	}
}
