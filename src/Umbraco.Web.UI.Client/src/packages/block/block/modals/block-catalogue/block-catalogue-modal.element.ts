import { UMB_BLOCK_WORKSPACE_MODAL } from '../../workspace/index.js';
import { UMB_BLOCK_MANAGER_CONTEXT } from '../../context/index.js';
import type { UmbBlockCatalogueModalData, UmbBlockCatalogueModalValue } from './block-catalogue-modal.token.js';
import {
	css,
	customElement,
	html,
	ifDefined,
	nothing,
	repeat,
	state,
	when,
} from '@umbraco-cms/backoffice/external/lit';
import { transformServerPathToClientPath } from '@umbraco-cms/backoffice/utils';
import { UmbModalRouteRegistrationController } from '@umbraco-cms/backoffice/router';
import { UmbPickerContext } from '@umbraco-cms/backoffice/picker';
import { UmbRepositoryItemsManager } from '@umbraco-cms/backoffice/repository';
import { UMB_DOCUMENT_TYPE_ITEM_REPOSITORY_ALIAS } from '@umbraco-cms/backoffice/document-type';
import { UMB_MODAL_CONTEXT, UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';
import { UMB_SERVER_CONTEXT } from '@umbraco-cms/backoffice/server';
import type { UmbBlockTypeGroup, UmbBlockTypeWithGroupKey } from '@umbraco-cms/backoffice/block-type';
import type { UmbDocumentTypeItemModel } from '@umbraco-cms/backoffice/document-type';
import type { UmbDeselectedEvent, UmbSelectedEvent, UmbSelectionChangeEvent } from '@umbraco-cms/backoffice/event';
import type { UUIInputEvent } from '@umbraco-cms/backoffice/external/uui';
import type { UmbEntityOpenedEvent } from '@umbraco-cms/backoffice/entity';

type UmbBlockTypeItemWithGroupKey = UmbBlockTypeWithGroupKey & UmbDocumentTypeItemModel;

@customElement('umb-block-catalogue-modal')
export class UmbBlockCatalogueModalElement extends UmbModalBaseElement<
	UmbBlockCatalogueModalData,
	UmbBlockCatalogueModalValue
> {
	readonly #itemManager = new UmbRepositoryItemsManager<UmbDocumentTypeItemModel>(
		this,
		UMB_DOCUMENT_TYPE_ITEM_REPOSITORY_ALIAS,
	);

	#pickerContext = new UmbPickerContext(this);

	#search = '';

	#serverUrl = '';

	private _groupedBlocks: Array<{ name?: string; blocks: Array<UmbBlockTypeItemWithGroupKey> }> = [];

	@state()
	private _activeView: 'create' | 'clipboard' | 'library' = 'create';

	@state()
	private _searchQuery = '';

	#hasLibraryElements = false;

	@state()
	private _workspacePath?: string;

	@state()
	private _filtered: Array<{ name?: string; blocks: Array<UmbBlockTypeItemWithGroupKey> }> = [];

	@state()
	private _manager?: typeof UMB_BLOCK_MANAGER_CONTEXT.TYPE;

	@state()
	private _loading = true;

	constructor() {
		super();

		this.consumeContext(UMB_SERVER_CONTEXT, (instance) => {
			this.#serverUrl = instance?.getServerUrl() ?? '';
		});

		this.consumeContext(UMB_MODAL_CONTEXT, (modalContext) => {
			if (modalContext?.data.createBlockInWorkspace) {
				new UmbModalRouteRegistrationController(this, UMB_BLOCK_WORKSPACE_MODAL)
					//.addAdditionalPath('block') // No need for additional path specification in this context as this is for sure the only workspace we want to open here.
					.onSetup(() => {
						return {
							data: { preset: {}, originData: (modalContext.data as UmbBlockCatalogueModalData).originData },
						};
					})
					.onSubmit(() => {
						// When workspace is submitted, we want to close this modal.
						this.modalContext?.submit();
					})
					.observeRouteBuilder((routeBuilder) => {
						this._workspacePath = routeBuilder({});
					});
			}
		});

		this.consumeContext(UMB_BLOCK_MANAGER_CONTEXT, (manager) => {
			this._manager = manager;
		});

		this.observe(
			this.#itemManager.items,
			async (items) => {
				this.#observeBlockTypes(items);
			},
			null,
		);

		this.#pickerContext.search.updateConfig({ providerAlias: 'Umb.SearchProvider.Element' });
		this.#pickerContext.selection.setMultiple(false);
		this.observe(
			this.#pickerContext.search.query,
			(query) => {
				this._searchQuery = query?.query ?? '';
			},
			null,
		);
		this.observe(
			this.#pickerContext.selection.selection,
			(selection) => {
				const elementKey = selection[0];
				this.value = elementKey ? { library: { elementKey } } : undefined;
			},
			null,
		);
	}

	override connectedCallback() {
		super.connectedCallback();
		if (!this.data) return;

		this.#hasLibraryElements = (this.data.libraryAllowedElementTypeKeys?.length ?? 0) > 0;
		if (this.data.openLibrary && this.#hasLibraryElements) {
			this._activeView = 'library';
		} else if (this.data.openClipboard) {
			this._activeView = 'clipboard';
		} else {
			this._activeView = 'create';
		}

		this.#itemManager.setUniques(this.data.blocks.map((block) => block.contentElementTypeKey));
	}

	#observeBlockTypes(items: Array<UmbDocumentTypeItemModel> | undefined) {
		if (!items?.length) return;

		const lookup = items.reduce(
			(acc, item) => {
				acc[item.unique] = {
					...item,
					name: this.localize.string(item.name),
					description: this.localize.string(item.description),
				};
				return acc;
			},
			{} as { [key: string]: UmbDocumentTypeItemModel },
		);

		const blocks: Array<UmbBlockTypeItemWithGroupKey> =
			this.data?.blocks?.map((block) => ({ ...(lookup[block.contentElementTypeKey] ?? {}), ...block })) ?? [];

		const blockGroups: Array<UmbBlockTypeGroup> = this.data?.blockGroups ?? [];

		const noGroupBlocks = blocks.filter((block) => !blockGroups.find((group) => group.key === block.groupKey));

		const grouped = blockGroups.map((group) => ({
			name: this.localize.string(group.name),
			blocks: blocks.filter((block) => block.groupKey === group.key),
		}));

		this._groupedBlocks = [{ blocks: noGroupBlocks }, ...grouped];

		this.#updateFiltered();

		this._loading = false;
	}

	#updateFiltered() {
		if (this.#search.length === 0) {
			this._filtered = this._groupedBlocks;
		} else {
			const search = this.#search.toLowerCase();
			this._filtered = this._groupedBlocks.map((group) => {
				return {
					...group,
					blocks: group.blocks.filter(
						(block) =>
							block.label?.toLowerCase().includes(search) ||
							block.name?.toLowerCase().includes(search) ||
							block.description?.toLowerCase().includes(search),
					),
				};
			});
		}
	}

	#onSearch(e: UUIInputEvent) {
		this.#search = e.target.value as string;
		this.#updateFiltered();
	}

	#chooseBlock(contentElementTypeKey: string) {
		this.value = {
			create: {
				contentElementTypeKey,
			},
		};
		this.modalContext?.submit();
	}

	async #onClipboardPickerSelectionChange(event: UmbSelectionChangeEvent) {
		const target = event.target as any;
		const selection = target?.selection || [];
		this.value = {
			clipboard: {
				selection,
			},
		};
	}

	async #onClipboardPickerCardEntityOpened(event: UmbEntityOpenedEvent) {
		const selected = event.unique;
		this.value = {
			clipboard: {
				selection: [selected],
			},
		};
		this.modalContext?.submit();
	}

	#canSubmit() {
		switch (this._activeView) {
			case 'clipboard':
				return !!this.value && 'clipboard' in this.value && this.value.clipboard.selection.length > 0;
			case 'library':
				return !!this.value && 'library' in this.value;
			default:
				return false;
		}
	}

	#openClipboard() {
		if (this._activeView !== 'clipboard') {
			this.#pickerContext.selection.clearSelection();
			this.value = {
				clipboard: {
					selection: [],
				},
			};
		}
		this._activeView = 'clipboard';
	}

	override render() {
		return html`
			<umb-body-layout headline=${this.localize.term('blockEditor_addBlock')}>
				${this.#renderViews()}${this.#renderMain()}
				<div slot="actions">
					<uui-button label=${this.localize.term('general_close')} @click=${this._rejectModal}></uui-button>
					${this.#canSubmit()
						? html`<uui-button
								label=${this.localize.term('general_submit')}
								look="primary"
								color="positive"
								@click=${this._submitModal}></uui-button>`
						: nothing}
				</div>
			</umb-body-layout>
		`;
	}

	#renderMain() {
		if (!this._manager) return nothing;
		switch (this._activeView) {
			case 'clipboard':
				return this.#renderClipboard();
			case 'library':
				return this.#renderLibrary();
			default:
				return this.#renderCreateEmpty();
		}
	}

	#renderClipboard() {
		return html`
			<umb-clipboard-entry-picker
				.config=${{ multiple: true, asyncFilter: this.data?.clipboardFilter }}
				@selection-change=${this.#onClipboardPickerSelectionChange}
				@entity-opened=${this.#onClipboardPickerCardEntityOpened}></umb-clipboard-entry-picker>
		`;
	}

	#renderLibrary() {
		return html`
			<umb-picker-search-field></umb-picker-search-field>
			<umb-picker-search-result .pickableFilter=${this.#librarySelectableFilter}></umb-picker-search-result>
			${when(
				!this._searchQuery,
				() => html`
					<uui-box>
						<umb-tree
							alias="Umb.Tree.Element"
							.props=${this.#libraryTreeProps}
							@selected=${this.#onLibraryElementSelected}
							@deselected=${this.#onLibraryElementDeselected}></umb-tree>
					</uui-box>
				`,
			)}
		`;
	}

	#librarySelectableFilter = (item: any) => {
		if (item.isFolder) return false;
		const allowedKeys = this.data?.libraryAllowedElementTypeKeys;
		if (!allowedKeys?.length) return true;
		return allowedKeys.includes(item.documentType?.unique ?? '');
	};

	#libraryTreeProps = {
		hideTreeItemActions: true,
		hideTreeRoot: true,
		selectableFilter: this.#librarySelectableFilter,
		selectionManager: this.#pickerContext.selection,
	};

	#onLibraryElementSelected(event: UmbSelectedEvent) {
		event.stopPropagation();
		if (event.unique) this.#pickerContext.selection.select(event.unique);
	}

	#onLibraryElementDeselected(event: UmbDeselectedEvent) {
		event.stopPropagation();
		if (event.unique) this.#pickerContext.selection.deselect(event.unique);
	}

	#renderCreateEmpty() {
		if (this._loading) return html`<div id="loader"><uui-loader></uui-loader></div>`;

		return html`
			${when(
				this.data?.blocks && this.data?.blocks.length > 8,
				() => html`
					<uui-input
						id="search"
						name="block-search"
						@input=${this.#onSearch}
						label=${this.localize.term('general_search')}
						placeholder=${this.localize.term('placeholders_search')}>
						<uui-icon name="icon-search" slot="prepend"></uui-icon>
					</uui-input>
				`,
			)}
			${repeat(
				this._filtered,
				(group) => group.name,
				(group) => html`
					${when(group.name && group.blocks.length !== 0 && group.name !== '', () => html`<h4>${group.name}</h4>`)}
					<div class="blockGroup">
						${repeat(
							group.blocks,
							(block) => block.contentElementTypeKey,
							(block) => this.#renderBlockTypeCard(block),
						)}
					</div>
				`,
			)}
		`;
	}

	#renderBlockTypeCard(block: UmbBlockTypeItemWithGroupKey) {
		const href =
			this._workspacePath && this._manager!.getContentTypeHasProperties(block.contentElementTypeKey)
				? `${this._workspacePath}create/${block.contentElementTypeKey}`
				: undefined;

		const path = block.thumbnail ? transformServerPathToClientPath(block.thumbnail) : undefined;
		const imgSrc = path ? new URL(path, this.#serverUrl)?.href : undefined;

		return html`
			<umb-figure-card
				href=${ifDefined(href)}
				name=${block.name}
				description=${ifDefined(block.description)}
				.backgroundColor=${block.backgroundColor}
				@open=${() => this.#chooseBlock(block.contentElementTypeKey)}>
				${when(
					imgSrc,
					(src) => html`<img src=${src} alt="" decoding="async" />`,
					() => html`<umb-icon name=${block.icon ?? ''} color=${ifDefined(block.iconColor)}></umb-icon>`,
				)}
				<slot name="actions" slot="actions"> </slot>
			</umb-figure-card>
		`;
	}

	#renderViews() {
		return html`
			<uui-tab-group slot="navigation">
				<uui-tab
					label=${this.localize.term('blockEditor_tabCreateEmpty')}
					?active=${this._activeView === 'create'}
					@click=${() => (this._activeView = 'create')}>
					<umb-localize key="blockEditor_tabCreateEmpty">Create Empty</umb-localize>
					<uui-icon slot="icon" name="icon-add"></uui-icon>
				</uui-tab>
				${when(
					this.#hasLibraryElements,
					() => html`
						<uui-tab
							label=${this.localize.term('blockEditor_tabLibrary')}
							?active=${this._activeView === 'library'}
							@click=${() => (this._activeView = 'library')}>
							<umb-localize key="blockEditor_tabLibrary">Library</umb-localize>
							<uui-icon slot="icon" name="icon-link"></uui-icon>
						</uui-tab>
					`,
				)}
				<uui-tab
					label=${this.localize.term('blockEditor_tabClipboard')}
					?active=${this._activeView === 'clipboard'}
					@click=${this.#openClipboard}>
					<umb-localize key="blockEditor_tabClipboard">Clipboard</umb-localize>
					<uui-icon slot="icon" name="icon-clipboard"></uui-icon>
				</uui-tab>
			</uui-tab-group>
		`;
	}

	static override styles = [
		css`
			#loader {
				display: flex;
				justify-content: center;
			}

			#search {
				width: 100%;
				align-items: center;
				margin-bottom: var(--uui-size-layout-1);

				> uui-icon {
					padding-inline-start: var(--uui-size-space-3);
				}
			}

			.blockGroup {
				display: grid;
				gap: 1rem;
				grid-template-columns: repeat(auto-fill, minmax(min(var(--umb-card-medium-min-width), 100%), 1fr));
			}

			uui-tab-group {
				--uui-tab-divider: var(--uui-color-border);
				border-left: 1px solid var(--uui-color-border);
				border-right: 1px solid var(--uui-color-border);
			}
		`,
	];
}

export default UmbBlockCatalogueModalElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-block-catalogue-modal': UmbBlockCatalogueModalElement;
	}
}
