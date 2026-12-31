import { UmbUserGroupCollectionRepository } from '../../collection/repository/index.js';
import type { UmbUserGroupDetailModel } from '../../types.js';
import type { UMB_USER_GROUP_PICKER_MODAL } from './user-group-picker-modal.token.js';
import { css, customElement, html, nothing, repeat, state, when } from '@umbraco-cms/backoffice/external/lit';
import type { PropertyValues } from '@umbraco-cms/backoffice/external/lit';
import { debounce, UmbDeprecation, UmbSelectionManager } from '@umbraco-cms/backoffice/utils';
import { umbFocus } from '@umbraco-cms/backoffice/lit-element';
import { UmbDeselectedEvent, UmbSelectedEvent } from '@umbraco-cms/backoffice/event';
import { UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';
import type { UUIInputEvent, UUIMenuItemEvent } from '@umbraco-cms/backoffice/external/uui';
import { UmbApiError, UmbCancelError } from '@umbraco-cms/backoffice/resources';

import '../../components/user-group-ref/user-group-ref.element.js';

@customElement('umb-user-group-picker-modal')
export class UmbUserGroupPickerModalElement extends UmbModalBaseElement<
	typeof UMB_USER_GROUP_PICKER_MODAL.DATA,
	typeof UMB_USER_GROUP_PICKER_MODAL.VALUE
> {
	@state()
	private _filteredItems: Array<UmbUserGroupDetailModel> = [];

	@state()
	private _userGroups: Array<UmbUserGroupDetailModel> = [];

	@state()
	private _loadError?: Error;

	#debouncedFilter = debounce((filter: string) => {
		this._filteredItems = filter
			? this._userGroups.filter(
					(userGroup) =>
						userGroup.alias.toLowerCase().includes(filter) || userGroup.name.toLowerCase().includes(filter),
				)
			: this._userGroups;
	}, 500);

	#selectionManager = new UmbSelectionManager(this);

	#userGroupCollectionRepository = new UmbUserGroupCollectionRepository(this);

	constructor() {
		super();

		this.#observeUserGroups();
	}

	override connectedCallback() {
		super.connectedCallback();

		this.#selectionManager.setSelectable(true);
		this.#selectionManager.setMultiple(this.data?.multiple ?? false);
		this.#selectionManager.setSelection(this.value?.selection ?? []);

		this.observe(this.#selectionManager.selection, (selection) => this.updateValue({ selection }), 'selectionObserver');
	}

	protected override willUpdate(_changedProperties: PropertyValues): void {
		super.willUpdate(_changedProperties);

		// eslint-disable-next-line @typescript-eslint/no-deprecated
		if (_changedProperties.has('data') && this.data?.filter) {
			new UmbDeprecation({
				deprecated: 'The `filter` option of the user group picker modal data has no effect.',
				removeInVersion: '21.0.0',
				solution: 'Use `pickableFilter` to prevent user groups from being picked instead.',
			}).warn();
		}
	}

	async #observeUserGroups() {
		const { error, asObservable } = await this.#userGroupCollectionRepository.requestAllItems();
		if (error) {
			if (!UmbCancelError.isUmbCancelError(error)) this._loadError = error;
			return;
		}

		this.observe(asObservable(), (items) => (this._userGroups = this._filteredItems = items), 'umbUserGroupsObserver');
	}

	#onSelected(event: UUIMenuItemEvent, item: UmbUserGroupDetailModel) {
		if (!item.unique) throw new Error('User group unique is required');
		event.stopPropagation();

		this.#selectionManager.select(item.unique);

		this.requestUpdate();
		this.modalContext?.dispatchEvent(new UmbSelectedEvent(item.unique));
	}

	#onDeselected(event: UUIMenuItemEvent, item: UmbUserGroupDetailModel) {
		if (!item.unique) throw new Error('User group unique is required');
		event.stopPropagation();

		this.#selectionManager.deselect(item.unique);

		this.requestUpdate();
		this.modalContext?.dispatchEvent(new UmbDeselectedEvent(item.unique));
	}

	#isPickable(userGroup: UmbUserGroupDetailModel) {
		return this.data?.pickableFilter ? this.data.pickableFilter(userGroup) : true;
	}

	#onFilterInput(event: UUIInputEvent) {
		const query = (event.target.value as string) || '';
		this.#debouncedFilter(query.toLowerCase());
	}

	#onSubmit() {
		this.updateValue({ selection: this.#selectionManager.getSelection() });
		this._submitModal();
	}

	#renderLoadError() {
		if (!this._loadError) return nothing;
		const forbidden = UmbApiError.isUmbApiError(this._loadError) && this._loadError.status === 403;
		return html`<p>${this.localize.term(forbidden ? 'picker_loadForbiddenMessage' : 'picker_loadErrorMessage')}</p>`;
	}

	override render() {
		return html`
			<umb-body-layout headline=${this.localize.term('user_chooseUserGroup', true)}>
				<uui-box>
					<uui-input
						type="search"
						id="filter"
						label=${this.localize.term('placeholders_filter')}
						placeholder=${this.localize.term('placeholders_filter')}
						@input=${this.#onFilterInput}
						${umbFocus()}>
						<uui-icon name="search" slot="prepend" id="filter-icon"></uui-icon>
					</uui-input>
					${this.#renderLoadError()}
					${repeat(
						this._filteredItems,
						(userGroup) => userGroup.alias,
						(userGroup) => html`
							<umb-user-group-ref
								.name=${userGroup.name}
								select-only
								?selectable=${this.#isPickable(userGroup)}
								?disabled=${!this.#isPickable(userGroup)}
								?selected=${this.#selectionManager.isSelected(userGroup.unique)}
								?documentRootAccess=${userGroup.documentRootAccess}
								.documentStartNode=${!userGroup.documentRootAccess ? userGroup.documentStartNode?.unique : null}
								?mediaRootAccess=${userGroup.mediaRootAccess}
								.mediaStartNode=${!userGroup.mediaRootAccess ? userGroup.mediaStartNode?.unique : null}
								.sections=${userGroup.sections}
								.description=${userGroup.description}
								@selected=${(event: UUIMenuItemEvent) => this.#onSelected(event, userGroup)}
								@deselected=${(event: UUIMenuItemEvent) => this.#onDeselected(event, userGroup)}>
								${when(userGroup.icon, () => html`<umb-icon name=${userGroup.icon!} slot="icon"></umb-icon>`)}
							</umb-user-group-ref>
						`,
					)}
				</uui-box>
				<div slot="actions">
					<uui-button label=${this.localize.term('general_cancel')} @click=${this._rejectModal}></uui-button>
					<uui-button
						label=${this.localize.term('buttons_choose')}
						look="primary"
						color="positive"
						@click=${this.#onSubmit}></uui-button>
				</div>
			</umb-body-layout>
		`;
	}

	static override styles = [
		css`
			#filter {
				width: 100%;
				margin-bottom: var(--uui-size-space-4);
			}

			#filter-icon {
				display: flex;
				color: var(--uui-color-border);
				height: 100%;
				padding-left: var(--uui-size-space-2);
			}
		`,
	];
}

export default UmbUserGroupPickerModalElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-user-group-picker-modal': UmbUserGroupPickerModalElement;
	}
}
