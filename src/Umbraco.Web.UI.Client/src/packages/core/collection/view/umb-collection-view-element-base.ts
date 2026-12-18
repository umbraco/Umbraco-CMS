import { UMB_COLLECTION_CONTEXT } from '../default/index.js';
import type { ManifestCollectionView, UmbCollectionItemModel } from '../types.js';
import { property, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';

/**
 * Abstract base class for collection view elements.
 * Provides shared state management, selection handling, and context consumption for collection views.
 */
export abstract class UmbCollectionViewElementBase<
	CollectionItemType extends UmbCollectionItemModel = UmbCollectionItemModel,
	ManifestType extends Omit<ManifestCollectionView, 'meta'> = ManifestCollectionView,
> extends UmbLitElement {
	@property({ attribute: false })
	manifest?: ManifestType | undefined;

	@state()
	protected _items: Array<CollectionItemType> = [];

	@state()
	protected _selectable = false;

	@state()
	protected _multiple = false;

	@state()
	protected _selectOnly = false;

	@state()
	protected _selection: Array<string | null> = [];

	@state()
	protected _loading = false;

	@state()
	protected _hideItemActions = false;

	@state()
	protected _itemHrefs: Map<string, string> = new Map();

	#collectionContext?: typeof UMB_COLLECTION_CONTEXT.TYPE;

	constructor() {
		super();

		this.consumeContext(UMB_COLLECTION_CONTEXT, (instance) => {
			this.#collectionContext = instance;

			this.observe(
				this.#collectionContext?.selection.selectable,
				(selectable) => (this._selectable = selectable ?? false),
				'umbCollectionSelectableObserver',
			);

			this.observe(
				this.#collectionContext?.selectOnly,
				(selectOnly) => {
					this._selectOnly = selectOnly ?? false;
				},
				'umbCollectionSelectOnlyObserver',
			);

			this.observe(
				this.#collectionContext?.selection.selection,
				(selection) => (this._selection = selection ?? []),
				'umbCollectionSelectionObserver',
			);

			this.observe(
				this.#collectionContext?.selection.multiple,
				(multiple) => (this._multiple = multiple ?? false),
				'umbCollectionSelectionMultipleObserver',
			);

			this.observe(
				this.#collectionContext?.hideItemActions,
				(hideItemActions) => (this._hideItemActions = hideItemActions ?? false),
				'umbCollectionHideItemActionsObserver',
			);

			this.observe(
				this.#collectionContext?.items,
				async (items) => {
					this._items = items ?? [];
					await this.#updateItemHrefs();
				},
				'umbCollectionItemsObserver',
			);
		});
	}

	/**
	 * Determines if an item is selectable
	 * @param {CollectionItemType} item - The item to check for selectability.
	 * @returns {boolean} True if the item is selectable, false otherwise.
	 */
	protected _isSelectableItem(item: CollectionItemType): boolean {
		if (!this._selectable) {
			return false;
		}

		if (!this.#collectionContext?.selection.selectableFilter) {
			return true;
		}

		return this.#collectionContext.selection.selectableFilter(item);
	}

	/**
	 * Selects an item in the collection.
	 * @param {string} unique - The unique identifier of the item to select.
	 */
	protected _selectItem(unique: CollectionItemType['unique']) {
		this.#collectionContext?.selection.select(unique);
	}

	/**
	 * Deselects an item in the collection.
	 * @param {string} unique - The unique identifier of the item to deselect.
	 */
	protected _deselectItem(unique: CollectionItemType['unique']) {
		this.#collectionContext?.selection.deselect(unique);
	}

	/**
	 * Sets the current selection in the collection.
	 * Select all and deselect all report every added or removed id. `setSelection` writes the array
	 * without a selected or deselected event, so a picker that copies its selection from those events
	 * would show the rows as ticked and still leave Choose disabled.
	 * @param {Array<string>} selection - An array of unique identifiers representing the new selection.
	 */
	protected _setSelection(selection: Array<string>) {
		const manager = this.#collectionContext?.selection;
		if (!manager) return;

		// Single selection has no select-all. The silent write keeps the first id and emits nothing.
		if (manager.getMultiple() === false) {
			manager.setSelection(selection);
			return;
		}

		this.#syncMultipleSelection(manager, selection);
	}

	#syncMultipleSelection(
		manager: NonNullable<typeof UMB_COLLECTION_CONTEXT.TYPE>['selection'],
		selection: Array<string>,
	) {
		const next = new Set(selection);
		const removed = manager.getSelection().filter((unique) => unique === null || !next.has(unique));
		removed.forEach((unique) => manager.deselect(unique));

		const added = [...next].filter((unique) => !manager.isSelected(unique));
		added.forEach((unique) => manager.select(unique));
	}

	/**
	 * Checks if an item is currently selected.
	 * @param {string} unique - The unique identifier of the item to check.
	 * @returns {boolean} True if the item is selected, false otherwise.
	 */
	protected _isSelectedItem(unique: CollectionItemType['unique']): boolean {
		return this.#collectionContext?.selection.isSelected(unique) ?? false;
	}

	async #updateItemHrefs() {
		const entries = await Promise.all(
			this._items.map(async (item) => {
				const href = await this.#collectionContext?.requestItemHref?.(item);
				return item.unique && href ? ([item.unique, href] as const) : null;
			}),
		);
		this._itemHrefs = new Map(entries.filter((entry): entry is [string, string] => entry !== null));
	}
}
