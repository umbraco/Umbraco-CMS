import { UMB_DATATYPE_WORKSPACE_MODAL } from '../../workspace/data-type-workspace.modal-token.js';
import { UMB_DATA_TYPE_ENTITY_TYPE, UMB_DATA_TYPE_ROOT_ENTITY_TYPE } from '../../entity.js';
import { UmbDataTypeCollectionRepository } from '../../collection/index.js';
import type { UmbDataTypeItemModel } from '../../repository/index.js';
import { UMB_CREATE_DATA_TYPE_WORKSPACE_PATH_PATTERN } from '../../paths.js';
import { UMB_DATA_TYPE_PERMISSION_CREATE } from '../../permissions/constants.js';
import { UMB_DATA_TYPE_PICKER_FLOW_DATA_TYPE_PICKER_MODAL } from './data-type-picker-flow-data-type-picker-modal.token.js';
import type {
	UmbDataTypePickerFlowModalData,
	UmbDataTypePickerFlowModalValue,
} from './data-type-picker-flow-modal.token.js';
import { css, customElement, html, nothing, repeat, state, when } from '@umbraco-cms/backoffice/external/lit';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { umbFocus } from '@umbraco-cms/backoffice/lit-element';
import { UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';
import { UmbModalRouteRegistrationController } from '@umbraco-cms/backoffice/router';
import { UmbPaginationManager, debounce, fromCamelCaseIfCamelCase } from '@umbraco-cms/backoffice/utils';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import { UMB_CONTENT_TYPE_WORKSPACE_CONTEXT } from '@umbraco-cms/backoffice/content-type';
import { UMB_PROPERTY_TYPE_WORKSPACE_CONTEXT } from '@umbraco-cms/backoffice/property-type';
import { UmbPropertyEditorUISearchController } from '@umbraco-cms/backoffice/property-editor';
import type { ManifestPropertyEditorUi } from '@umbraco-cms/backoffice/property-editor';
import type { UmbModalRouteBuilder } from '@umbraco-cms/backoffice/router';
import type { UUIInputEvent } from '@umbraco-cms/backoffice/external/uui';
import { umbPermissionRegistry } from '@umbraco-cms/backoffice/permission';

const MAX_SUGGESTIONS = 5;

@customElement('umb-data-type-picker-flow-modal')
export class UmbDataTypePickerFlowModalElement extends UmbModalBaseElement<
	UmbDataTypePickerFlowModalData,
	UmbDataTypePickerFlowModalValue
> {
	#initPromise!: Promise<unknown>;

	public override set data(value: UmbDataTypePickerFlowModalData) {
		super.data = value;
		if (value?.suggestionQuery) {
			this.#loadSuggestions(value.suggestionQuery).catch(this.#onSearchError);
		}
	}

	@state()
	private _groupedDataTypes?: Array<{ key: string; items: Array<UmbDataTypeItemModel> }> = [];

	@state()
	private _groupedPropertyEditorUIs: Array<{ key: string; items: Array<ManifestPropertyEditorUi> }> = [];

	@state()
	private _suggestedPropertyEditorUIs: Array<ManifestPropertyEditorUi> = [];

	@state()
	private _currentPage = 1;

	@state()
	private _dataTypePickerModalRouteBuilder?: UmbModalRouteBuilder;

	@state()
	private _isFiltering = false;

	@state()
	private _isCreateAllowed = false;

	pagination = new UmbPaginationManager();

	#collectionRepository;

	#createDataTypeModal!: UmbModalRouteRegistrationController<
		typeof UMB_DATATYPE_WORKSPACE_MODAL.DATA,
		typeof UMB_DATATYPE_WORKSPACE_MODAL.VALUE
	>;

	#currentFilterQuery = '';

	#dataTypes: Array<UmbDataTypeItemModel> = [];

	#groupLookup: Record<string, string> = {};

	#propertyEditorUIs: Array<ManifestPropertyEditorUi> = [];

	#searchController = new UmbPropertyEditorUISearchController(this);
	#suggestionSearchController = new UmbPropertyEditorUISearchController(this);

	constructor() {
		super();

		this.#collectionRepository = new UmbDataTypeCollectionRepository(this);
		this.#init();

		this.observe(
			umbPermissionRegistry.permissionDecision(this, { allOf: [UMB_DATA_TYPE_PERMISSION_CREATE] }),
			({ permitted }) => (this._isCreateAllowed = permitted === true),
			null,
		);
	}

	#createDataType(propertyEditorUiAlias: string) {
		const createPath = UMB_CREATE_DATA_TYPE_WORKSPACE_PATH_PATTERN.generateLocal({
			parentEntityType: UMB_DATA_TYPE_ROOT_ENTITY_TYPE,
			parentUnique: null,
		});

		// TODO: Could be nice with a more pretty way to prepend to the URL:
		// Open create modal:
		this.#createDataTypeModal.open({ uiAlias: propertyEditorUiAlias }, createPath);
	}

	async #init() {
		this.pagination.setCurrentPageNumber(1);
		this.pagination.setPageSize(100);

		this.#initPromise = Promise.all([
			this.observe(umbExtensionsRegistry.byType('propertyEditorUi'), (propertyEditorUIs) => {
				// Only include Property Editor UIs which has Property Editor Schema Alias
				this.#propertyEditorUIs = propertyEditorUIs
					.filter((propertyEditorUi) => !!propertyEditorUi.meta.propertyEditorSchemaAlias)
					.sort((a, b) => a.meta.label.localeCompare(b.meta.label));

				this.#groupLookup = Object.fromEntries(propertyEditorUIs.map((ui) => [ui.alias, ui.meta.group]));
				this.#searchController.setPropertyEditorUIs(this.#propertyEditorUIs);
				this.#suggestionSearchController.setPropertyEditorUIs(this.#propertyEditorUIs);

				this.#performFiltering().catch(this.#onSearchError);
			}).asPromise(),
		]);

		new UmbModalRouteRegistrationController(this, UMB_DATA_TYPE_PICKER_FLOW_DATA_TYPE_PICKER_MODAL)
			.addAdditionalPath(':uiAlias')
			.onSetup((routingInfo) => {
				return {
					data: {
						propertyEditorUiAlias: routingInfo.uiAlias,
					},
					value: undefined,
				};
			})
			.onSubmit((submitData) => {
				if (submitData?.dataTypeId) {
					this.#select(submitData.dataTypeId);
					this._submitModal();
				} else if (submitData?.createNewWithPropertyEditorUiAlias) {
					this.#createDataType(submitData.createNewWithPropertyEditorUiAlias);
				}
			})
			.observeRouteBuilder((routeBuilder) => {
				this._dataTypePickerModalRouteBuilder = routeBuilder;
				this.requestUpdate('_dataTypePickerModalRouteBuilder');
			});

		this.#createDataTypeModal = new UmbModalRouteRegistrationController(this, UMB_DATATYPE_WORKSPACE_MODAL)
			.addAdditionalPath(':uiAlias')
			.onSetup(async (params) => {
				// TODO: Make it possible to have no callback, and make it possible to use getContext with a callback.
				// TODO: Make sure a onSetup rejection ends up closing the modal and firing a good error message in the console. eventually calling onReject.
				const contentContextConsumer = this.consumeContext(
					UMB_CONTENT_TYPE_WORKSPACE_CONTEXT,
					() => {},
				).passContextAliasMatches();
				const propContextConsumer = this.consumeContext(
					UMB_PROPERTY_TYPE_WORKSPACE_CONTEXT,
					() => {},
				).passContextAliasMatches();
				const [contentContext, propContext] = await Promise.all([
					contentContextConsumer.asPromise(),
					propContextConsumer.asPromise(),
					this.#initPromise,
				]);
				if (!contentContext || !propContext) {
					throw new Error('Could not get content or property context');
				}
				this.removeUmbController(contentContextConsumer);
				this.removeUmbController(propContextConsumer);
				const propertyEditorUiManifest = this.#propertyEditorUIs.find((ui) => ui.alias === params.uiAlias);
				const propertyEditorName = this.localize.string(
					propertyEditorUiManifest?.meta?.label || propertyEditorUiManifest?.name || '#general_notFound',
				);
				const dataTypeName = `${contentContext?.getName() ?? ''} - ${propContext.getName() ?? ''} - ${propertyEditorName}`;

				return {
					data: {
						entityType: UMB_DATA_TYPE_ENTITY_TYPE,
						preset: { editorUiAlias: params.uiAlias, name: dataTypeName },
					},
				};
			})
			.onSubmit((value) => {
				this.#select(value?.unique);
				this._submitModal();
			});
	}

	async #loadSuggestions(propertyLabel: string) {
		try {
			await this.#initPromise;
			const results = await this.#suggestionSearchController.search(propertyLabel);
			this._suggestedPropertyEditorUIs = results.slice(0, MAX_SUGGESTIONS);
		} catch (error) {
			if ((error as DOMException)?.name !== 'AbortError') throw error;
		}
	}

	async #getDataTypes() {
		try {
			this.pagination.setCurrentPageNumber(this._currentPage);

			const { data } = await this.#collectionRepository.requestCollection({
				skip: this.pagination.getSkip(),
				take: this.pagination.getPageSize(),
				name: this.#currentFilterQuery,
			});

			this.pagination.setTotalItems(data?.total ?? 0);

			if (this.pagination.getCurrentPageNumber() > 1) {
				this.#dataTypes = [...this.#dataTypes, ...(data?.items ?? [])];
			} else {
				this.#dataTypes = data?.items ?? [];
			}
		} finally {
			this._isFiltering = false;
		}
	}

	#handleDataTypeClick(dataType: UmbDataTypeItemModel) {
		if (dataType.unique) {
			this.#select(dataType.unique);
			this._submitModal();
		}
	}

	#select(unique: string | undefined) {
		this.value = { selection: unique ? [unique] : [] };
	}

	async #onLoadMore() {
		this._currentPage = this._currentPage + 1;
		this.#handleFiltering().catch(this.#onSearchError);
	}

	#onFilterInput(event: UUIInputEvent) {
		this._isFiltering = true;
		this.#currentFilterQuery = (event.target.value as string).toLowerCase();
		this.#debouncedFilterInput();
	}

	#debouncedFilterInput = debounce(() => {
		this._currentPage = 1;
		this.#handleFiltering().catch(this.#onSearchError);
	}, 250);

	#onSearchError = (error: unknown) => {
		if ((error as DOMException)?.name !== 'AbortError') {
			console.error(error);
		}
	};

	override disconnectedCallback() {
		super.disconnectedCallback();
		this.#debouncedFilterInput.cancel();
	}

	async #handleFiltering() {
		await this.#getDataTypes();
		await this.#performFiltering();
	}

	#resolveGroupName(group: string): string {
		if (group.startsWith('#')) {
			return this.localize.string(group);
		}

		// Backward compatibility: external packages may still register camelCase group names.
		return fromCamelCaseIfCamelCase(group);
	}

	async #performFiltering() {
		if (this.#currentFilterQuery) {
			const filteredDataTypes = this.#dataTypes
				.filter((dataType) => dataType.name?.toLowerCase().includes(this.#currentFilterQuery))
				.sort((a, b) => a.name.localeCompare(b.name));

			this._groupedDataTypes = this.#groupDataTypes(filteredDataTypes);

			try {
				const filteredUIs = await this.#searchController.search(this.#currentFilterQuery);
				this._groupedPropertyEditorUIs = this.#groupUIs(filteredUIs);
			} catch (error) {
				if ((error as DOMException)?.name !== 'AbortError') throw error;
			}
		} else {
			this._groupedDataTypes = [];
			this._groupedPropertyEditorUIs = this.#groupUIs(this.#propertyEditorUIs);
		}
	}

	#groupDataTypes(dataTypes: Array<UmbDataTypeItemModel>) {
		// eslint-disable-next-line @typescript-eslint/ban-ts-comment
		// @ts-expect-error
		const grouped = Object.groupBy(dataTypes, (dataType: UmbDataTypeItemModel) =>
			this.#resolveGroupName(this.#groupLookup[dataType.propertyEditorUiAlias] ?? 'Uncategorized'),
		);

		return Object.keys(grouped)
			.sort((a, b) => a.localeCompare(b))
			.map((key) => ({ key, items: grouped[key] as Array<UmbDataTypeItemModel> }));
	}

	#groupUIs(uis: Array<ManifestPropertyEditorUi>) {
		// eslint-disable-next-line @typescript-eslint/ban-ts-comment
		// @ts-expect-error
		const grouped = Object.groupBy(uis, (propertyEditorUi: ManifestPropertyEditorUi) =>
			this.#resolveGroupName(propertyEditorUi.meta.group ?? 'Uncategorized'),
		);

		return Object.keys(grouped)
			.sort((a, b) => a.localeCompare(b))
			.map((key) => ({ key, items: grouped[key] as Array<ManifestPropertyEditorUi> }));
	}

	override render() {
		return html`
			<umb-body-layout headline=${this.localize.term('defaultdialogs_selectEditor')} class="uui-text">
				<uui-box> ${this.#renderFilter()} ${this.#renderGrid()} </uui-box>
				<div slot="actions">
					<uui-button label=${this.localize.term('general_close')} @click=${this._rejectModal}></uui-button>
				</div>
			</umb-body-layout>
		`;
	}

	#renderGrid() {
		return this.#currentFilterQuery
			? this.#renderFilteredList()
			: html`${this.#renderSuggestions()}${this.#renderUIs()}`;
	}

	#renderSuggestions() {
		if (this._suggestedPropertyEditorUIs.length === 0) return nothing;
		return html`
			<h5 class="category-name">
				<umb-localize key="contentTypeEditor_suggestedEditors">Suggestions</umb-localize>
			</h5>
			${this.#renderGroupUIs(this._suggestedPropertyEditorUIs)}
			<hr />
		`;
	}

	#renderFilter() {
		return html` <uui-input
			type="search"
			id="filter"
			@input=${this.#onFilterInput}
			placeholder=${this.localize.term('placeholders_filter')}
			label=${this.localize.term('placeholders_filter')}
			${umbFocus()}>
			<div slot="prepend">
				${this._isFiltering
					? html`<uui-loader-circle id="filtering-indicator"></uui-loader-circle>`
					: html`<uui-icon name="search"></uui-icon>`}
			</div>
		</uui-input>`;
	}

	#renderFilteredList() {
		if (!this._groupedDataTypes) return nothing;
		if (!this._groupedPropertyEditorUIs) return nothing;

		const showCreate = this._isCreateAllowed && this._groupedPropertyEditorUIs.length > 0;

		if (this._groupedDataTypes.length === 0 && !showCreate) {
			return html`<p>Nothing matches your search, try another search term.</p>`;
		}

		return html`
			${when(
				this._groupedDataTypes.length > 0,
				() => html`
					<h5 class="choice-type-headline">
						<umb-localize key="contentTypeEditor_searchResultSettings">Available configurations</umb-localize>
					</h5>
					${this.#renderDataTypes()} ${this.#renderLoadMore()}
				`,
			)}
			${when(
				showCreate,
				() => html`
					<h5 class="choice-type-headline">
						<umb-localize key="contentTypeEditor_searchResultEditors">Create a new configuration</umb-localize>
					</h5>
					${this.#renderUIs(true)}
				`,
			)}
		`;
	}

	#renderLoadMore() {
		if (this._currentPage >= this.pagination.getTotalPages()) return;
		return html`<uui-button @click=${this.#onLoadMore} look="secondary" label="Load more"></uui-button>`;
	}

	#renderDataTypes() {
		if (!this._groupedDataTypes) return nothing;

		// TODO: Fix so we can have Data Types grouped. (or choose not to group them)
		return this._groupedDataTypes.map(
			(group) => html`
				<h5 class="category-name">${group.key}</h5>
				${this.#renderGroupDataTypes(group.items)}
			`,
		);
	}

	#renderUIs(createAsNewOnPick?: boolean) {
		if (!this._groupedPropertyEditorUIs) return nothing;

		return this._groupedPropertyEditorUIs.map(
			(group) => html`
				<h5 class="category-name">${group.key}</h5>
				${this.#renderGroupUIs(group.items, createAsNewOnPick)}
			`,
		);
	}

	#renderGroupUIs(uis: Array<ManifestPropertyEditorUi>, createAsNewOnPick?: boolean) {
		return html`
			<ul id="item-grid">
				${this._dataTypePickerModalRouteBuilder
					? repeat(
							uis,
							(propertyEditorUI) => propertyEditorUI.alias,
							(propertyEditorUI) => {
								return html`<li class="item">${this.#renderDataTypeButton(propertyEditorUI, createAsNewOnPick)}</li>`;
							},
						)
					: ''}
			</ul>
		`;
	}

	#renderDataTypeButton(propertyEditorUI: ManifestPropertyEditorUi, createAsNewOnPick?: boolean) {
		const label = this.localize.string(propertyEditorUI.meta.label || propertyEditorUI.name);
		if (createAsNewOnPick) {
			return html`
				<uui-button label=${label} @click=${() => this.#createDataType(propertyEditorUI.alias)}>
					${this.#renderItemContent(label, propertyEditorUI)}
				</uui-button>
			`;
		} else {
			return html`
				<uui-button label=${label} href=${this._dataTypePickerModalRouteBuilder!({ uiAlias: propertyEditorUI.alias })}>
					${this.#renderItemContent(label, propertyEditorUI)}
				</uui-button>
			`;
		}
	}

	#renderItemContent(label: string, propertyEditorUI: ManifestPropertyEditorUi) {
		return html`
			<div class="item-content">
				<umb-icon name=${propertyEditorUI.meta.icon} class="icon"></umb-icon>
				<span class="label" title=${label}>${label}</span>
			</div>
		`;
	}

	#renderGroupDataTypes(dataTypes: Array<UmbDataTypeItemModel>) {
		return html`
			<ul id="item-grid">
				${repeat(
					dataTypes,
					(dataType) => dataType.unique,
					(dataType) => html`
						<li class="item" ?selected=${this.value.selection.includes(dataType.unique)}>
							<uui-button .label=${dataType.name} type="button" @click=${() => this.#handleDataTypeClick(dataType)}>
								<div class="item-content">
									<umb-icon name=${dataType.icon ?? 'icon-circle-dotted'} class="icon"></umb-icon>
									<span class="label" title=${dataType.name}>${dataType.name}</span>
								</div>
							</uui-button>
						</li>
					`,
				)}
			</ul>
		`;
	}

	static override styles = [
		UmbTextStyles,
		css`
			#filter {
				width: 100%;
				margin-bottom: var(--uui-size-space-4);
			}

			uui-input [slot='prepend'] {
				display: flex;
				align-items: center;
			}

			#filtering-indicator {
				margin-left: 7px;
			}

			#item-grid {
				display: grid;
				grid-template-columns: repeat(auto-fill, minmax(100px, 1fr));
				margin: 0;
				padding: 0;
			}

			#item-grid:not(:last-child) {
				padding-bottom: var(--uui-size-space-5);
			}

			#item-grid .item {
				list-style: none;
				height: 100%;
				width: 100%;
				border: 1px solid transparent;
				border-radius: var(--uui-border-radius);
				box-sizing: border-box;
				color: var(--uui-color-interactive);
			}

			#item-grid .item:hover {
				background: var(--uui-color-surface-emphasis);
				color: var(--uui-color-interactive-emphasis);
				cursor: pointer;
			}

			#item-grid .item uui-button {
				--uui-button-padding-left-factor: 0;
				--uui-button-padding-right-factor: 0;
				--uui-button-padding-top-factor: 0;
				--uui-button-padding-bottom-factor: 0;
				width: 100%;
				height: 100%;
			}

			#item-grid .item .item-content {
				text-align: center;
				box-sizing: border-box;

				padding: var(--uui-size-space-2);

				display: flex;
				flex-direction: column;
				align-items: center;
				justify-content: flex-start;
				height: 100%;
				width: 100%;
				word-break: break-word;
			}

			#item-grid .item .icon {
				font-size: 2em;
				margin-bottom: var(--uui-size-space-2);
			}

			#item-grid .item .label {
				max-width: 100%;
				min-width: 0;
				display: -webkit-box;
				overflow: hidden;
				padding-bottom: 0.1em;
			}

			.category-name {
				text-transform: capitalize;
			}

			.choice-type-headline {
				border-bottom: 1px solid var(--uui-color-divider);
			}

			.loader-container {
				display: flex;
				justify-content: center;
				align-items: center;
				padding: var(--uui-size-space-6);
			}
		`,
	];
}

export default UmbDataTypePickerFlowModalElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-data-type-picker-flow-modal': UmbDataTypePickerFlowModalElement;
	}
}
