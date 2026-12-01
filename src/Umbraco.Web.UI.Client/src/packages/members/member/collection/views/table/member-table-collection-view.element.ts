import type { UmbMemberCollectionFilterModel, UmbMemberCollectionModel } from '../../types.js';
import { UMB_MEMBER_COLLECTION_CONTEXT } from '../../member-collection.context-token.js';
import type { UmbMemberCollectionContext } from '../../member-collection.context.js';
import { UmbMemberKind } from '../../../utils/index.js';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import type {
	UmbTableColumn,
	UmbTableConfig,
	UmbTableDeselectedEvent,
	UmbTableElement,
	UmbTableItem,
	UmbTableOrderedEvent,
	UmbTableSelectedEvent,
} from '@umbraco-cms/backoffice/components';
import { css, html, customElement, state } from '@umbraco-cms/backoffice/external/lit';
import type { PropertyValues } from '@umbraco-cms/backoffice/external/lit';
import { UmbCollectionViewElementBase } from '@umbraco-cms/backoffice/collection';
import { UMB_MEMBER_GROUP_UNIQUES_VALUE_TYPE } from '@umbraco-cms/backoffice/member-group';
import { UmbMemberTypeItemRepository } from '@umbraco-cms/backoffice/member-type';
import { UmbDirection } from '@umbraco-cms/backoffice/utils';

@customElement('umb-member-table-collection-view')
export class UmbMemberTableCollectionViewElement extends UmbCollectionViewElementBase<UmbMemberCollectionModel> {
	@state()
	private _tableConfig: UmbTableConfig = {
		allowSelection: false,
	};

	readonly #systemColumns: Array<UmbTableColumn> = [
		{
			name: this.localize.term('general_name'),
			alias: 'memberName',
			allowSorting: true,
		},
		{
			name: this.localize.term('general_username'),
			alias: 'memberUsername',
			allowSorting: true,
		},
		{
			name: this.localize.term('general_email'),
			alias: 'memberEmail',
			allowSorting: true,
		},
		{
			name: this.localize.term('treeHeaders_memberGroups'),
			alias: 'memberGroups',
		},
		{
			name: this.localize.term('content_membertype'),
			alias: 'memberType',
			allowSorting: true,
		},
		{
			name: this.localize.term('member_kind'),
			alias: 'memberKind',
		},
	];

	@state()
	private _tableColumns: Array<UmbTableColumn> = [];

	@state()
	private _tableItems: Array<UmbTableItem> = [];

	@state()
	private _orderingColumn = 'memberUsername';

	@state()
	private _orderingDesc = false;

	#collectionContext?: UmbMemberCollectionContext;
	#memberTypeItemRepository = new UmbMemberTypeItemRepository(this);

	constructor() {
		super();

		this.consumeContext(UMB_MEMBER_COLLECTION_CONTEXT, (instance) => {
			this.#collectionContext = instance;
			this.#observeOrdering();
		});
	}

	readonly #columnAliasToOrderBy: Record<string, string> = {
		memberName: 'name',
		memberUsername: 'username',
		memberEmail: 'email',
		memberType: 'memberType',
	};

	override willUpdate(changedProperties: PropertyValues) {
		super.willUpdate(changedProperties);

		if (
			changedProperties.has('_selectable') ||
			changedProperties.has('_multiple') ||
			changedProperties.has('_selectOnly')
		) {
			this._tableConfig = {
				allowSelection: this._selectable,
				allowSelectAll: this._multiple,
				selectOnly: this._selectOnly,
			};
		}

		// The rows carry their own selectability and link, so they are rebuilt when selection or select-only
		// mode changes too - not just when the members change.
		if (
			changedProperties.has('_items') ||
			changedProperties.has('_selectable') ||
			changedProperties.has('_selectOnly') ||
			changedProperties.has('_hideItemActions')
		) {
			this._tableColumns = [
				...this.#systemColumns,
				...(this._hideItemActions ? [] : [{ name: '', alias: 'entityActions', align: 'right' } as UmbTableColumn]),
			];
			void this.#createTableItems(this._items);
		}
	}

	#handleOrdering(event: UmbTableOrderedEvent) {
		const table = event.target as UmbTableElement;
		const orderingColumn = table.orderingColumn;
		const orderingDesc = table.orderingDesc;
		const orderBy = orderingColumn ? this.#columnAliasToOrderBy[orderingColumn] : undefined;

		if (orderBy) {
			this._orderingColumn = orderingColumn;
			this._orderingDesc = orderingDesc;
			this.#collectionContext?.setFilter({
				orderBy,
				orderDirection: orderingDesc ? UmbDirection.DESCENDING : UmbDirection.ASCENDING,
			});
		}
	}

	#onSelected(event: UmbTableSelectedEvent) {
		event.stopPropagation();
		const itemId = event.getItemId();

		// The table sends the same event for a single row and for select all.
		if (itemId) {
			this._selectItem(itemId);
		} else {
			this._setSelection((event.target as UmbTableElement).selection);
		}
	}

	#onDeselected(event: UmbTableDeselectedEvent) {
		event.stopPropagation();
		const itemId = event.getItemId();

		// The table sends the same event for a single row and for deselect all.
		if (itemId) {
			this._deselectItem(itemId);
		} else {
			this._setSelection((event.target as UmbTableElement).selection);
		}
	}

	#observeOrdering() {
		if (!this.#collectionContext) return;

		this.observe(
			this.#collectionContext.filter,
			(filter) => {
				const { orderBy, orderDirection } = filter as UmbMemberCollectionFilterModel;
				const column = Object.entries(this.#columnAliasToOrderBy).find(([, alias]) => alias === orderBy)?.[0];
				if (!column) return;
				this._orderingColumn = column;
				this._orderingDesc = orderDirection === UmbDirection.DESCENDING;
			},
			'umbCollectionOrderingObserver',
		);
	}

	async #createTableItems(members: Array<UmbMemberCollectionModel>) {
		const memberTypeUniques = members.map((member) => member.memberType.unique);
		const { data: memberTypes } = await this.#memberTypeItemRepository.requestItems(memberTypeUniques);

		this._tableItems = members.map((member) => {
			// TODO: get correct variant name
			const name = member.variants[0].name;
			const kind =
				member.kind === UmbMemberKind.API
					? this.localize.term('member_memberKindApi')
					: member.kind === UmbMemberKind.EXTERNAL_ONLY
						? this.localize.term('member_memberKindExternalOnly')
						: this.localize.term('member_memberKindDefault');

			const memberType = memberTypes?.find((type) => type.unique === member.memberType.unique);

			return {
				id: member.unique,
				icon: memberType?.icon || 'icon-user',
				entityType: member.entityType,
				selectable: this._isSelectableItem(member),
				data: [
					{
						columnAlias: 'memberName',
						// While select-only (i.e. in a picker), the name must not navigate away from the picker.
						value: this._selectOnly
							? name
							: html`<a href=${'section/member-management/workspace/member/edit/' + member.unique}>${name}</a>`,
					},
					{
						columnAlias: 'memberUsername',
						value: member.username,
					},
					{
						columnAlias: 'memberEmail',
						value: member.email,
					},
					{
						columnAlias: 'memberGroups',
						value: html`<umb-value-summary-extension
							.valueType=${UMB_MEMBER_GROUP_UNIQUES_VALUE_TYPE}
							.value=${member.groups}></umb-value-summary-extension>`,
					},
					{
						columnAlias: 'memberType',
						value: memberType?.name,
					},
					{
						columnAlias: 'memberKind',
						value: kind,
					},
					{
						columnAlias: 'entityActions',
						value: html`<umb-entity-actions-table-column-view
							.value=${{
								entityType: member.entityType,
								unique: member.unique,
								name: member.variants[0].name,
							}}></umb-entity-actions-table-column-view>`,
					},
				],
			};
		});
	}

	override render() {
		return html`
			<umb-table
				.config=${this._tableConfig}
				.columns=${this._tableColumns}
				.items=${this._tableItems}
				.selection=${this._selection}
				.orderingColumn=${this._orderingColumn}
				.orderingDesc=${this._orderingDesc}
				@selected=${this.#onSelected}
				@deselected=${this.#onDeselected}
				@ordered=${this.#handleOrdering}></umb-table>
		`;
	}

	static override styles = [
		UmbTextStyles,
		css`
			:host {
				display: flex;
				flex-direction: column;
			}
		`,
	];
}

export default UmbMemberTableCollectionViewElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-member-table-collection-view': UmbMemberTableCollectionViewElement;
	}
}
