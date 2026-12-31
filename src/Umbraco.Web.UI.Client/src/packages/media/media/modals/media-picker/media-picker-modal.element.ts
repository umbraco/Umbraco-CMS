import { UmbMediaItemRepository } from '../../repository/index.js';
import { UmbMediaTreeRepository } from '../../tree/media-tree.repository.js';
import { UMB_MEDIA_ROOT_ENTITY_TYPE } from '../../entity.js';
import { UmbMediaSearchProvider } from '../../search/index.js';
import type { UmbDropzoneMediaElement } from '../../dropzone/index.js';
import type {
	UmbMediaTreeItemModel,
	UmbMediaSearchItemModel,
	UmbMediaItemModel,
	UmbMediaItemVariantModel,
} from '../../types.js';
import { UmbMediaPickerContext } from './media-picker.context.js';
import type { UmbMediaPathModel } from './types.js';
import type { UmbMediaPickerFolderPathElement } from './components/media-picker-folder-path.element.js';
import type { UmbMediaPickerTableColumnNameValue } from './components/media-picker-table-column-name.element.js';
import type { UmbMediaPickerModalData, UmbMediaPickerModalValue } from './media-picker-modal.token.js';
import {
	css,
	customElement,
	html,
	ifDefined,
	nothing,
	query,
	repeat,
	state,
} from '@umbraco-cms/backoffice/external/lit';
import { debounce, UmbDeprecation, UmbPaginationManager } from '@umbraco-cms/backoffice/utils';
import { observeMultiple } from '@umbraco-cms/backoffice/observable-api';
import { UmbFileDropzoneItemStatus } from '@umbraco-cms/backoffice/dropzone';
import { UmbMediaTypeStructureRepository } from '@umbraco-cms/backoffice/media-type';
import { UmbPickerModalBaseElement } from '@umbraco-cms/backoffice/picker';
import { UmbApiError, UmbCancelError } from '@umbraco-cms/backoffice/resources';
import { UMB_CURRENT_USER_CONTEXT } from '@umbraco-cms/backoffice/current-user';
import { UMB_PROPERTY_TYPE_BASED_PROPERTY_CONTEXT } from '@umbraco-cms/backoffice/content';
import { UMB_VARIANT_CONTEXT, umbResolveVariantName } from '@umbraco-cms/backoffice/variant';
import type { PropertyValues } from '@umbraco-cms/backoffice/external/lit';
import type { UmbDropzoneChangeEvent } from '@umbraco-cms/backoffice/dropzone';
import type { UmbEntityModel, UmbEntityOpenedEvent } from '@umbraco-cms/backoffice/entity';
import type { UmbInteractionMemoryModel } from '@umbraco-cms/backoffice/interaction-memory';
import type { UmbPickerContext } from '@umbraco-cms/backoffice/picker';
import type {
	UmbTableColumn,
	UmbTableConfig,
	UmbTableDeselectedEvent,
	UmbTableItem,
	UmbTableSelectedEvent,
} from '@umbraco-cms/backoffice/components';
import type { UmbSelectionChangeEvent } from '@umbraco-cms/backoffice/event';
import type {
	UUIInputEvent,
	UUIPaginationEvent,
	UUIPopoverContainerElement,
} from '@umbraco-cms/backoffice/external/uui';

import './components/index.js';
import '@umbraco-cms/backoffice/imaging';

const root: UmbMediaPathModel = { name: 'Media', unique: null, entityType: UMB_MEDIA_ROOT_ENTITY_TYPE };

type UmbMediaPickerView = 'cards' | 'table';

// TODO: investigate how we can reuse the picker-search-field element, picker context etc.
@customElement('umb-media-picker-modal')
export class UmbMediaPickerModalElement extends UmbPickerModalBaseElement<
	UmbMediaTreeItemModel,
	UmbMediaPickerModalData,
	UmbMediaPickerModalValue
> {
	#mediaTreeRepository = new UmbMediaTreeRepository(this);
	#mediaItemRepository = new UmbMediaItemRepository(this);
	#mediaSearchProvider = new UmbMediaSearchProvider(this);
	#mediaTypeStructureRepository = new UmbMediaTypeStructureRepository(this);

	#folderTypeUniques = new Set<string>();

	#hasMediaRootAccess = false;
	#mediaStartNodeUniques: Array<string> = [];

	/* TODO: We currently only rely on the interactionMemory manager in the picker interface which is correctly implemented in the Media Picker
	Remove this type cast when MediaPicker has implemented the full PickerContext interface */
	protected override _pickerContext = new UmbMediaPickerContext(this) as unknown as UmbPickerContext;

	#dataType?: { unique: string };

	@state()
	private _selectableFilter: (item: UmbMediaTreeItemModel | UmbMediaSearchItemModel) => boolean = () => true;

	@state()
	private _currentChildren: Array<UmbMediaTreeItemModel> = [];

	@state()
	private _currentPage = 1;

	@state()
	private _currentTotalPages = 0;

	@state()
	private _searchResult: Array<UmbMediaSearchItemModel> = [];

	@state()
	private _searchFrom: UmbEntityModel | undefined;

	@state()
	private _searchQuery = '';

	@state()
	private _currentMediaEntity: UmbMediaPathModel = root;

	@state()
	private _isSelectionMode = false;

	@state()
	private _startNode: UmbMediaItemModel | undefined;

	@state()
	private _noAccess = false;

	@state()
	private _searching: boolean = false;

	@state()
	private _openClipboard = false;

	@state()
	private _loadError?: Error;

	@state()
	private _searchError?: Error;

	@query('#dropzone')
	private _dropzone!: UmbDropzoneMediaElement;

	@query('#media-picker-view-popover')
	private _viewPopover?: UUIPopoverContainerElement;

	@state()
	private _currentView: UmbMediaPickerView = 'cards';

	#pagingMap = new Map<string, UmbPaginationManager>();
	#contextCulture?: string | null;
	@state()
	private _displayCulture?: string | null;

	@state()
	private _fallbackCulture?: string | null;
	#locationInteractionMemoryUnique: string = 'UmbMediaItemPickerLocation';
	#viewInteractionMemoryUnique: string = 'UmbMediaItemPickerView';

	constructor() {
		super();

		this.consumeContext(UMB_PROPERTY_TYPE_BASED_PROPERTY_CONTEXT, (context) => {
			this.observe(context?.dataType, (dataType) => {
				this.#dataType = dataType;
			});
		});

		this.consumeContext(UMB_VARIANT_CONTEXT, (context) => {
			this.observe(context?.culture, (culture) => {
				this.#contextCulture = culture;
			});
			this.observe(context?.displayCulture, (displayCulture) => {
				this._displayCulture = displayCulture;
			});
			this.observe(context?.fallbackCulture, (fallbackCulture) => {
				this._fallbackCulture = fallbackCulture;
			});
		});

		this.consumeContext(UMB_CURRENT_USER_CONTEXT, (context) => {
			if (!context) return;
			this.observe(
				observeMultiple([context.hasMediaRootAccess, context.mediaStartNodeUniques]),
				([hasMediaRootAccess, mediaStartNodeUniques]) => {
					this.#hasMediaRootAccess = hasMediaRootAccess ?? false;
					this.#mediaStartNodeUniques = mediaStartNodeUniques?.map((x) => x.unique) ?? [];
					this.#checkMediaAccess();
				},
				'umbCurrentUserMediaAccessObserver',
			);
		});
	}

	#resolveName(variants: Array<UmbMediaItemVariantModel>): string {
		return umbResolveVariantName(variants, this._displayCulture, this._fallbackCulture);
	}

	override async connectedCallback(): Promise<void> {
		super.connectedCallback();
		if (this.data?.pickableFilter) {
			// TODO: investigate why we need the ts-ignore here
			// eslint-disable-next-line @typescript-eslint/ban-ts-comment
			// @ts-ignore
			this._selectableFilter = this.data?.pickableFilter;
		}
	}

	protected override willUpdate(_changedProperties: PropertyValues): void {
		super.willUpdate(_changedProperties);

		// eslint-disable-next-line @typescript-eslint/no-deprecated
		if (_changedProperties.has('data') && this.data?.filter) {
			new UmbDeprecation({
				deprecated: 'The `filter` option of UmbMediaPickerModalData has no effect.',
				removeInVersion: '21.0.0',
				solution: 'Use `pickableFilter` to prevent media from being picked instead.',
			}).warn();
		}
	}

	protected override updated(_changedProperties: PropertyValues): void {
		super.updated(_changedProperties);
		if (_changedProperties.has('_currentMediaEntity')) {
			this.#checkMediaAccess();
		}
	}

	async #checkMediaAccess(): Promise<void> {
		// Root access grants access to the entire media tree.
		if (this.#hasMediaRootAccess) {
			this._noAccess = false;
			return;
		}

		// Without root access and without any start-nodes the user has no media access at all.
		if (this.#mediaStartNodeUniques.length === 0) {
			this._noAccess = true;
			return;
		}

		const unique = this._currentMediaEntity.unique;

		// The media root is only accessible with root access (handled above).
		if (unique === null) {
			this._noAccess = true;
			return;
		}

		// is the current media item a start-node? If so, access is granted.
		if (this.#mediaStartNodeUniques.includes(unique)) {
			this._noAccess = false;
			return;
		}

		// Get ancestors of the current media item and check if any of them are start-nodes. If so, access is granted:
		// TODO: This is also requested by the media-picker-folder-path.element.ts, we should optimize that to only become one request.
		const { data, error } = await this.#mediaTreeRepository.requestTreeItemAncestors({
			treeItem: { unique, entityType: this._currentMediaEntity.entityType },
		});

		if (error) {
			throw new Error(`Failed to get ancestors of media item with unique ${unique}: ${error.message}`);
		}

		// If unique changed then user navigated in the mean time:
		if (this._currentMediaEntity.unique !== unique) return;

		const path = data?.map((item) => item.unique) ?? [unique];
		this._noAccess = !path.some((ancestorUnique) => this.#mediaStartNodeUniques.includes(ancestorUnique));
	}

	protected override async firstUpdated(_changedProperties: PropertyValues): Promise<void> {
		super.firstUpdated(_changedProperties);

		const startNode = this.data?.startNode;
		const locationFromMemory = this.#getLocationFromInteractionMemory();

		const uniquesToRequest = [startNode?.unique, locationFromMemory?.entity.unique].filter(
			(x) => x !== null && x !== undefined,
		);

		if (uniquesToRequest.length > 0) {
			const { data } = await this.#mediaItemRepository.requestItems(uniquesToRequest);

			this._startNode = data?.find((x) => x.unique === startNode?.unique);
			const locationMemoryItem = data?.find((x) => x.unique === locationFromMemory?.entity.unique);

			const source = locationMemoryItem || this._startNode;

			if (source) {
				this._currentMediaEntity = {
					name: this.#resolveName(source.variants),
					unique: source.unique,
					entityType: source.entityType,
					mediaType: { unique: source.mediaType.unique },
				};

				this._searchFrom = { unique: source.unique, entityType: source.entityType };
			}
		}

		const viewFromMemory = this.#getViewFromInteractionMemory();
		if (viewFromMemory) {
			this._currentView = viewFromMemory;
		}

		await this.#loadFolderTypes();
		this.#loadChildrenOfCurrentMediaItem();
	}

	async #loadFolderTypes() {
		const folderTypes = await this.#mediaTypeStructureRepository.requestMediaTypesOfFolders();
		this.#folderTypeUniques = new Set(folderTypes.map((ft) => ft.unique).filter((u): u is string => u != null));
	}

	// TODO: move to location manager in context
	async #loadChildrenOfCurrentMediaItem() {
		const key = this._currentMediaEntity.entityType + this._currentMediaEntity.unique;
		let paginationManager = this.#pagingMap.get(key);

		if (!paginationManager) {
			paginationManager = new UmbPaginationManager();
			paginationManager.setPageSize(100);
			this.#pagingMap.set(key, paginationManager);
		}

		const skip = paginationManager.getSkip();
		const take = paginationManager.getPageSize();

		const { data, error } = await this.#mediaTreeRepository.requestTreeItemsOf({
			parent: {
				unique: this._currentMediaEntity.unique,
				entityType: this._currentMediaEntity.entityType,
			},
			dataType: this.#dataType,
			paging: { skip, take },
		});

		this._loadError = UmbCancelError.isUmbCancelError(error) ? undefined : error;
		this._currentChildren = data?.items ?? [];
		paginationManager.setTotalItems(data?.total ?? 0);
		this._currentPage = paginationManager.getCurrentPageNumber();
		this._currentTotalPages = paginationManager.getTotalPages();
	}

	async #onDropzoneChange(evt: UmbDropzoneChangeEvent) {
		const target = evt.target as UmbDropzoneMediaElement;
		const uploadedItems = target.value;

		// Filter for successfully completed uploads only
		const completedItems = uploadedItems?.filter((item) => item.status === UmbFileDropzoneItemStatus.COMPLETE) ?? [];

		if (completedItems.length === 0) {
			return;
		}

		// Navigate to the last page where new items appear (they get highest SortOrder)
		await this.#navigateToLastPage();

		// Auto-select uploaded items based on picker mode (single vs multiple)
		const completedUniques = completedItems.map((item) => item.unique);

		if (this.data?.multiple) {
			// Multiple selection: add all uploaded items to selection, avoiding duplicates
			const existingSelection = this.value?.selection ?? [];
			const newSelection = [...new Set([...existingSelection, ...completedUniques])];
			this._isSelectionMode = newSelection.length > 0;
			this.updateValue({ selection: newSelection });
		} else {
			// Single selection: select the first uploaded item
			this._isSelectionMode = true;
			this.updateValue({ selection: [completedUniques[0]] });
		}
	}

	async #navigateToLastPage() {
		// First reload to get fresh total from server (including newly uploaded items)
		await this.#loadChildrenOfCurrentMediaItem();

		// If we're not on the last page, navigate there
		if (this._currentPage < this._currentTotalPages) {
			const key = this._currentMediaEntity.entityType + this._currentMediaEntity.unique;
			const paginationManager = this.#pagingMap.get(key);
			if (paginationManager) {
				paginationManager.setCurrentPageNumber(this._currentTotalPages);
				await this.#loadChildrenOfCurrentMediaItem();
			}
		}
	}

	#onViewSelect(view: UmbMediaPickerView) {
		this._currentView = view;
		this.#setViewInInteractionMemory(view);
		// TODO: This ignore is just needed for JSON SCHEMA TO WORK, As its not updated with latest TS yet.
		// eslint-disable-next-line @typescript-eslint/ban-ts-comment
		// @ts-ignore
		this._viewPopover?.hidePopover();
	}

	// TODO: move to location manager in context
	#onOpen(item: UmbMediaTreeItemModel | UmbMediaSearchItemModel) {
		this.#clearSearch();

		this._currentMediaEntity = {
			name: this.#resolveName(item.variants),
			unique: item.unique,
			entityType: item.entityType,
			mediaType: { unique: item.mediaType.unique },
		};

		// If the user has navigated into an item, we default to search only within that item.
		this._searchFrom = this._currentMediaEntity.unique
			? { unique: this._currentMediaEntity.unique, entityType: this._currentMediaEntity.entityType }
			: undefined;

		this.#loadChildrenOfCurrentMediaItem();

		this.#setLocationInInteractionMemory();
	}

	#onSelected(unique: string) {
		const selection = this.data?.multiple ? [...this.value.selection, unique] : [unique];
		this._isSelectionMode = selection.length > 0;
		this.updateValue({ selection });
	}

	#onDeselected(unique: string) {
		const selection = this.value.selection.filter((value) => value !== unique);
		this._isSelectionMode = selection.length > 0;
		this.updateValue({ selection });
	}

	// TODO: move to search manager in context
	#clearSearch() {
		this._searchQuery = '';
		this._searchResult = [];
		this._searchError = undefined;
	}

	// TODO: move to search manager in context
	async #searchMedia() {
		if (!this._searchQuery) {
			this.#clearSearch();
			this._searching = false;
			return;
		}

		const query = this._searchQuery;
		const { data, error } = await this.#mediaSearchProvider.search({
			query,
			includeTrashed: false,
			searchFrom: this._searchFrom,
			culture: this.#contextCulture,
			dataTypeUnique: this.#dataType?.unique,
			...this.data?.search?.queryParams,
		});

		this._searchError = UmbCancelError.isUmbCancelError(error) ? undefined : error;

		if (!data) {
			// No search results.
			this._searchResult = [];
			this._searching = false;
			return;
		}

		// Map urls for search results as we are going to show for all folders (as long they aren't trashed).
		this._searchResult = data.items;
		this._searching = false;
	}

	// TODO: move to search manager in context
	#debouncedSearch = debounce(() => {
		this.#searchMedia();
	}, 500);

	// TODO: move to search manager in context
	#onSearch(e: UUIInputEvent) {
		this._searchQuery = (e.target.value as string).toLocaleLowerCase();
		this._searching = true;
		this.#debouncedSearch();
	}

	#onPathChange(e: CustomEvent) {
		const newPath = e.target as UmbMediaPickerFolderPathElement;

		if (newPath.currentMedia) {
			this._currentMediaEntity = newPath.currentMedia;
		} else if (this._startNode) {
			this._currentMediaEntity = {
				name: this.#resolveName(this._startNode.variants),
				unique: this._startNode.unique,
				entityType: this._startNode.entityType,
			};
		} else {
			this._currentMediaEntity = root;
		}

		if (this._currentMediaEntity.unique) {
			this._searchFrom = { unique: this._currentMediaEntity.unique, entityType: this._currentMediaEntity.entityType };
		} else {
			this._searchFrom = undefined;
		}

		this.#setLocationInInteractionMemory();

		this.#loadChildrenOfCurrentMediaItem();
	}

	async #onPageChange(event: UUIPaginationEvent) {
		event.stopPropagation();
		const key = this._currentMediaEntity.entityType + this._currentMediaEntity.unique;

		const paginationManager = this.#pagingMap.get(key);

		if (!paginationManager) {
			throw new Error('Pagination manager not found');
		}

		paginationManager.setCurrentPageNumber(event.target.current);
		this.#pagingMap.set(key, paginationManager);

		await this.#loadChildrenOfCurrentMediaItem();
		this.shadowRoot?.querySelector('umb-body-layout')?.getScrollContainer()?.scrollTo({ top: 0, behavior: 'instant' });
	}

	#allowNavigateToMedia(item: UmbMediaTreeItemModel | UmbMediaSearchItemModel): boolean {
		return this.#folderTypeUniques.has(item.mediaType.unique) || item.hasChildren;
	}

	#getAncestorPath(item: UmbMediaTreeItemModel | UmbMediaSearchItemModel): string {
		const ancestors = 'ancestors' in item ? item.ancestors : undefined;
		return ancestors?.length ? ancestors.map((a) => a.name || '(Untitled)').join(' / ') : '';
	}

	// TODO: move to search manager in context
	#onSearchFromChange(e: CustomEvent) {
		const checked = (e.target as HTMLInputElement).checked;

		if (checked) {
			this._searchFrom = { unique: this._currentMediaEntity.unique, entityType: this._currentMediaEntity.entityType };
		} else {
			this._searchFrom = undefined;
		}
	}

	// TODO: move to location manager in context
	#setLocationInInteractionMemory() {
		// Add a memory entry with the latest location
		const memory: UmbInteractionMemoryModel = {
			unique: this.#locationInteractionMemoryUnique,
			value: {
				location: {
					entity: {
						entityType: this._currentMediaEntity.entityType,
						unique: this._currentMediaEntity.unique,
					},
				},
			},
		};

		this._pickerContext?.interactionMemory.setMemory(memory);
	}

	// TODO: move to location manager in context
	#getLocationFromInteractionMemory(): { entity: UmbEntityModel } | undefined {
		const memory = this._pickerContext.interactionMemory.getMemory(this.#locationInteractionMemoryUnique);
		return memory?.value?.location;
	}

	#setViewInInteractionMemory(view: UmbMediaPickerView) {
		const memory: UmbInteractionMemoryModel = {
			unique: this.#viewInteractionMemoryUnique,
			value: { view },
		};
		this._pickerContext?.interactionMemory.setMemory(memory);
	}

	#getViewFromInteractionMemory(): UmbMediaPickerView | undefined {
		const memory = this._pickerContext.interactionMemory.getMemory(this.#viewInteractionMemoryUnique);
		return memory?.value?.view;
	}

	override render() {
		return html`
			<umb-body-layout headline=${this.localize.term('defaultdialogs_chooseMedia')}>
				${this.#renderNavigation()}
				${this._openClipboard ? this.#renderClipboard() : html`${this.#renderBody()} ${this.#renderBreadcrumb()}`}
				<div slot="actions">
					<uui-button label=${this.localize.term('general_close')} @click=${this._rejectModal}></uui-button>
					<uui-button
						label=${this.localize.term('general_choose')}
						look="primary"
						color="positive"
						@click=${this._submitModal}></uui-button>
				</div>
			</umb-body-layout>
		`;
	}

	#renderNavigation() {
		if (!this.data?.clipboard?.enabled) return nothing;
		return html`
			<uui-tab-group slot="navigation">
				<uui-tab
					label=${this.localize.term('general_choose')}
					?active=${!this._openClipboard}
					@click=${() => (this._openClipboard = false)}>
					<umb-icon slot="icon" name="icon-picture"></umb-icon>
					${this.localize.term('general_choose')}
				</uui-tab>
				<uui-tab
					label=${this.localize.term('general_clipboard')}
					?active=${this._openClipboard}
					@click=${() => (this._openClipboard = true)}>
					<umb-icon slot="icon" name="icon-clipboard"></umb-icon>
					${this.localize.term('general_clipboard')}
				</uui-tab>
			</uui-tab-group>
		`;
	}

	#renderClipboard() {
		return html`
			<umb-clipboard-entry-picker
				.selection=${this.value?.clipboard?.selection ?? []}
				.config=${{
					multiple: this.data?.multiple ?? false,
					entryTypes: this.data?.clipboard?.types ?? [],
					pickableFilter: this.data?.clipboard?.pickableFilter,
				}}
				@selection-change=${this.#onClipboardSelectionChange}
				@entity-opened=${this.#onClipboardEntityOpened}></umb-clipboard-entry-picker>
		`;
	}

	#renderBody() {
		return html` ${this.#renderToolbar()}
			${this._searchQuery ? this.#renderSearchResult() : this.#renderCurrentChildren()}

			<umb-dropzone-media
				id="dropzone"
				multiple
				@change=${this.#onDropzoneChange}
				.parentUnique=${this._currentMediaEntity.unique}
				.noAccess=${this._noAccess}></umb-dropzone-media>`;
	}

	#renderEmptyState() {
		return html` <umb-empty-media-state @browse=${() => this._dropzone.browse()}> </umb-empty-media-state> `;
	}

	#renderLoadError(error: Error) {
		const forbidden = UmbApiError.isUmbApiError(error) && error.status === 403;
		return html`<p>${this.localize.term(forbidden ? 'picker_loadForbiddenMessage' : 'picker_loadErrorMessage')}</p>`;
	}

	#renderSearchResult() {
		return html`
			${!this._searchResult.length && !this._searching
				? this._searchError
					? this.#renderLoadError(this._searchError)
					: this.#renderEmptyState()
				: this._currentView === 'table'
					? this.#renderTable(this._searchResult)
					: html`<div id="media-grid">
							${repeat(
								this._searchResult,
								(item) => item.unique,
								(item) => this.#renderCard(item),
							)}
						</div>`}
		`;
	}

	#renderCurrentChildren() {
		return html`
			${!this._currentChildren.length
				? this._loadError
					? this.#renderLoadError(this._loadError)
					: this.#renderEmptyState()
				: html`${this._currentView === 'table'
						? this.#renderTable(this._currentChildren)
						: html`<div id="media-grid">
								${repeat(
									this._currentChildren,
									(item) => item.unique,
									(item) => this.#renderCard(item),
								)}
							</div>`}
					${this._currentTotalPages > 1
						? html`<uui-pagination
								.current=${this._currentPage}
								.total=${this._currentTotalPages}
								firstlabel=${this.localize.term('general_first')}
								previouslabel=${this.localize.term('general_previous')}
								nextlabel=${this.localize.term('general_next')}
								lastlabel=${this.localize.term('general_last')}
								@change=${this.#onPageChange}></uui-pagination>`
						: nothing}`}
		`;
	}

	#renderToolbar() {
		return html`
			<div id="toolbar">
				<div id="search">
					<uui-input
						name="media-search"
						label=${this.localize.term('general_search')}
						placeholder=${this.localize.term('placeholders_search')}
						@input=${this.#onSearch}
						value=${this._searchQuery}>
						<div slot="prepend">
							${this._searching
								? html`<uui-loader-circle id="searching-indicator"></uui-loader-circle>`
								: html`<uui-icon name="search"></uui-icon>`}
						</div>
					</uui-input>

					${this._currentMediaEntity.unique && this._currentMediaEntity.unique !== this._startNode?.unique
						? html`<uui-checkbox
								?checked=${this._searchFrom?.unique === this._currentMediaEntity.unique}
								@change=${this.#onSearchFromChange}
								label="Search only in ${this._currentMediaEntity.name}"></uui-checkbox>`
						: nothing}
				</div>
				<uui-button
					@click=${() => this._dropzone.browse()}
					label=${this.localize.term('general_upload')}
					look="outline"
					color="default"
					.disabled=${this._noAccess}></uui-button>
				<uui-button compact popovertarget="media-picker-view-popover" label=${this.localize.term('general_view')}>
					<umb-icon name=${this._currentView === 'cards' ? 'icon-grid' : 'icon-table'}></umb-icon>
				</uui-button>
				<uui-popover-container id="media-picker-view-popover" placement="bottom-end">
					<umb-popover-layout>
						<div id="view-dropdown">
							<uui-menu-item
								label=${this.localize.term('collection_cardViewLabel')}
								@click-label=${() => this.#onViewSelect('cards')}
								?active=${this._currentView === 'cards'}>
								<umb-icon slot="icon" name="icon-grid"></umb-icon>
							</uui-menu-item>
							<uui-menu-item
								label=${this.localize.term('collection_tableViewLabel')}
								@click-label=${() => this.#onViewSelect('table')}
								?active=${this._currentView === 'table'}>
								<umb-icon slot="icon" name="icon-table"></umb-icon>
							</uui-menu-item>
						</div>
					</umb-popover-layout>
				</uui-popover-container>
			</div>
		`;
	}

	#onClipboardSelectionChange(event: UmbSelectionChangeEvent) {
		const target = event.target as HTMLElement & { selection?: Array<string | null> };
		const selection = (target.selection ?? []).filter(
			(unique): unique is string => typeof unique === 'string' && unique.length > 0,
		);

		this.updateValue({ clipboard: { selection } });
	}

	#onClipboardEntityOpened(event: UmbEntityOpenedEvent) {
		this.updateValue({ clipboard: { selection: [event.unique] } });
		this._submitModal();
	}

	#renderCard(item: UmbMediaTreeItemModel | UmbMediaSearchItemModel) {
		const canNavigate = this.#allowNavigateToMedia(item);
		const selectable = this._selectableFilter(item);
		const disabled = !(selectable || canNavigate);
		const name = this.#resolveName(item.variants);
		return html`
			<uui-card-media
				class=${ifDefined(disabled ? 'not-allowed' : undefined)}
				title=${name}
				.name=${name}
				data-mark="${item.entityType}:${item.unique}"
				@open=${() => this.#onOpen(item)}
				@selected=${() => this.#onSelected(item.unique!)}
				@deselected=${() => this.#onDeselected(item.unique!)}
				?selected=${this.value?.selection?.find((value) => value === item.unique)}
				?selectable=${selectable}
				?select-only=${this._isSelectionMode || canNavigate === false}>
				<umb-media-thumbnail
					unique=${item.unique}
					alt=${name}
					icon=${item.mediaType.icon}
					file-ext=${ifDefined(item.extension)}></umb-media-thumbnail>
			</uui-card-media>
		`;
	}

	#buildTableItems(items: Array<UmbMediaTreeItemModel | UmbMediaSearchItemModel>): Array<UmbTableItem> {
		return items.map((item) => {
			const canNavigate = this.#allowNavigateToMedia(item);
			const selectable = this._selectableFilter(item);
			// When not in selection mode, navigable items open on click (matching card behaviour).
			// Mark them as non-selectable so the row doesn't intercept the click for selection.
			const selectableInTable = this._isSelectionMode ? selectable : !canNavigate && selectable;
			const nameColumnValue: UmbMediaPickerTableColumnNameValue = {
				name: this.#resolveName(item.variants),
				ancestorPath: this.#getAncestorPath(item) || undefined,
				navigate: canNavigate && !this._isSelectionMode ? () => this.#onOpen(item) : undefined,
			};
			return {
				id: item.unique,
				icon: item.mediaType.icon,
				selectable: selectableInTable,
				data: [
					{
						columnAlias: 'name',
						value: nameColumnValue,
					},
					{
						columnAlias: 'createDate',
						value: 'createDate' in item ? this.localize.dateTime(item.createDate) : '',
					},
				],
			};
		});
	}

	#onTableSelected(event: UmbTableSelectedEvent) {
		const itemId = event.getItemId();
		if (!itemId) return;
		this.#onSelected(itemId);
	}

	#onTableDeselected(event: UmbTableDeselectedEvent) {
		const itemId = event.getItemId();
		if (!itemId) return;
		this.#onDeselected(itemId);
	}

	#renderTable(items: Array<UmbMediaTreeItemModel | UmbMediaSearchItemModel>) {
		const tableColumns: Array<UmbTableColumn> = [
			{
				name: this.localize.term('general_name'),
				alias: 'name',
				elementName: 'umb-media-picker-table-column-name',
			},
			{
				name: this.localize.term('content_createDate'),
				alias: 'createDate',
			},
		];
		const tableConfig: UmbTableConfig = {
			allowSelection: true,
		};
		return html`
			<umb-table
				.config=${tableConfig}
				.columns=${tableColumns}
				.items=${this.#buildTableItems(items)}
				.selection=${this.value?.selection ?? []}
				@selected=${this.#onTableSelected}
				@deselected=${this.#onTableDeselected}></umb-table>
		`;
	}

	#renderBreadcrumb() {
		// hide the breadcrumb when doing a global search within another item
		// We do this to avoid confusion that the current search result is within the item shown in the breadcrumb.
		if (this._searchQuery && this._currentMediaEntity.unique && !this._searchFrom) {
			return nothing;
		}

		const startNode: UmbMediaPathModel | undefined = this._startNode
			? {
					entityType: this._startNode.entityType,
					unique: this._startNode.unique,
					name: this.#resolveName(this._startNode.variants),
				}
			: undefined;

		return html`<umb-media-picker-folder-path
			slot="footer-info"
			.currentMedia=${this._currentMediaEntity}
			.startNode=${startNode}
			@change=${this.#onPathChange}></umb-media-picker-folder-path>`;
	}

	static override styles = [
		css`
			uui-tab-group {
				--uui-tab-divider: var(--uui-color-border);
				border-left: 1px solid var(--uui-color-border);
				border-right: 1px solid var(--uui-color-border);
			}

			#toolbar {
				display: flex;
				gap: var(--uui-size-6);
				align-items: flex-start;
				margin-bottom: var(--uui-size-3);
			}
			#search {
				flex: 1;
			}

			#search uui-input {
				width: 100%;
				margin-bottom: var(--uui-size-3);
			}
			#search uui-input [slot='prepend'] {
				display: flex;
				align-items: center;
			}

			#searching-indicator {
				margin-left: 7px;
			}

			#media-grid {
				display: grid;
				gap: var(--uui-size-space-5);
				grid-template-columns: repeat(auto-fill, minmax(var(--umb-card-medium-min-width), 1fr));
				grid-auto-rows: var(--umb-card-medium-min-width);
				padding-bottom: 5px; /** The modal is a bit jumpy due to the img card focus/hover border. This fixes the issue. */
			}

			#media-grid umb-icon {
				font-size: var(--uui-size-8);
			}

			img {
				background-image: url('data:image/svg+xml;charset=utf-8,<svg xmlns="http://www.w3.org/2000/svg" width="100" height="100" fill-opacity=".1"><path d="M50 0h50v50H50zM0 50h50v50H0z"/></svg>');
				background-size: 10px 10px;
				background-repeat: repeat;
			}

			#actions {
				max-width: 100%;
			}

			umb-empty-media-state {
				padding: var(--uui-size-layout-1);
			}

			.not-allowed {
				cursor: not-allowed;
				opacity: 0.5;
			}

			uui-pagination {
				margin-top: var(--uui-size-layout-1);
			}

			#view-dropdown {
				padding: var(--uui-size-space-3);
				--uui-button-content-align: left;
				--uui-menu-item-flat-structure: 1;
			}

			umb-media-picker-folder-path {
				min-width: 0;
				flex: 1 1 0%;
			}
			div[slot='actions'] {
				flex-shrink: 0;
			}
		`,
	];
}

export default UmbMediaPickerModalElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-media-picker-modal': UmbMediaPickerModalElement;
	}
}
