import type { ManifestCollectionMenu } from '../extension/types.js';
import type { UmbCollectionRepository } from '../../repository/index.js';
import type { UmbCollectionItemModel } from '../../item/types.js';
import { UMB_COLLECTION_MENU_CONTEXT } from './default-collection-menu.context.token.js';
import { UmbContextBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbDeprecation, UmbPaginationManager, UmbSelectionManager } from '@umbraco-cms/backoffice/utils';
import { UmbChangeEvent } from '@umbraco-cms/backoffice/event';
import { UmbExtensionApiInitializer } from '@umbraco-cms/backoffice/extension-api';
import { umbExtensionsRegistry, type ManifestRepository } from '@umbraco-cms/backoffice/extension-registry';
import { UmbArrayState, UmbBasicState } from '@umbraco-cms/backoffice/observable-api';
import { UmbCancelError } from '@umbraco-cms/backoffice/resources';

export class UmbDefaultCollectionMenuContext extends UmbContextBase {
	public selectableFilter?: (item: UmbCollectionItemModel) => boolean = () => true;

	#hasWarnedFilterDeprecation = false;

	/**
	 * @deprecated Deprecated since v17. The built-in collection menu does not apply this option. Use `selectableFilter` to prevent items from being selected instead. Scheduled for removal in Umbraco 21.
	 */
	public set filter(value: ((item: UmbCollectionItemModel) => boolean) | undefined) {
		if (value && !this.#hasWarnedFilterDeprecation) {
			this.#hasWarnedFilterDeprecation = true;
			new UmbDeprecation({
				deprecated:
					'The `filter` property of UmbDefaultCollectionMenuContext is not applied by the built-in collection menu.',
				removeInVersion: '21.0.0',
				solution: 'Use `selectableFilter` to prevent items from being selected instead.',
			}).warn();
		}
		this.#filter = value;
	}
	public get filter(): ((item: UmbCollectionItemModel) => boolean) | undefined {
		return this.#filter ?? (() => true);
	}
	#filter?: (item: UmbCollectionItemModel) => boolean;
	public filterArgs?: Record<string, unknown>;

	public readonly selection = new UmbSelectionManager(this);
	public readonly pagination = new UmbPaginationManager();

	#items = new UmbArrayState<UmbCollectionItemModel>([], (x) => x.unique);
	items = this.#items.asObservable();

	#error = new UmbBasicState<Error | undefined>(undefined);
	/**
	 * The error of the latest request for the items, or `undefined` when it succeeded. A cancelled request is not an error.
	 */
	public readonly error = this.#error.asObservable();

	#manifest?: ManifestCollectionMenu;
	#repository?: UmbCollectionRepository;

	#paging = {
		skip: 0,
		take: 50,
	};

	#initResolver?: () => void;
	#initialized = false;

	#init = new Promise<void>((resolve) => {
		if (this.#initialized) {
			resolve();
		} else {
			this.#initResolver = resolve;
		}
	});

	constructor(host: UmbControllerHost) {
		super(host, UMB_COLLECTION_MENU_CONTEXT);

		this.pagination.setPageSize(this.#paging.take);
		//this.#consumeContexts();

		// listen for page changes on the pagination manager
		this.pagination.addEventListener(UmbChangeEvent.TYPE, this.#onPageChange);

		// always load the tree root because we need the root entity to reload the entire tree
		this.#loadItems();
	}

	/**
	 * Sets the manifest
	 * @param {ManifestCollectionMenu} manifest The collection menu manifest.
	 * @memberof UmbDefaultCollectionMenuContext
	 */
	public set manifest(manifest: ManifestCollectionMenu | undefined) {
		if (this.#manifest === manifest) return;
		this.#manifest = manifest;
		this.#observeRepository(this.#manifest?.meta.collectionRepositoryAlias);
	}
	public get manifest() {
		return this.#manifest;
	}

	#checkIfInitialized() {
		if (this.#repository) {
			this.#initialized = true;
			this.#initResolver?.();
		}
	}

	#onPageChange = (event: UmbChangeEvent) => {
		const target = event.target as UmbPaginationManager;
		this.#paging.skip = target.getSkip();
		this.#loadItems(true);
	};

	async #loadItems(loadMore = false) {
		await this.#init;

		const skip = loadMore ? this.#paging.skip : 0;
		const take = loadMore ? this.#paging.take : this.pagination.getCurrentPageNumber() * this.#paging.take;

		const { data, error } = await this.#repository!.requestCollection({
			...this.filterArgs,
			skip,
			take,
		});

		this.#error.setValue(UmbCancelError.isUmbCancelError(error) ? undefined : error);

		if (data) {
			if (loadMore) {
				const currentItems = this.#items.getValue();
				this.#items.setValue([...currentItems, ...data.items]);
			} else {
				this.#items.setValue(data.items);
			}

			this.pagination.setTotalItems(data.total);
		}
	}

	#observeRepository(repositoryAlias?: string) {
		if (!repositoryAlias) throw new Error('Collection Menu must have a repository alias.');

		new UmbExtensionApiInitializer<ManifestRepository<UmbCollectionRepository>>(
			this,
			umbExtensionsRegistry,
			repositoryAlias,
			[this],
			(permitted, ctrl) => {
				this.#repository = permitted ? ctrl.api : undefined;
				this.#checkIfInitialized();
			},
		);
	}
}

export { UmbDefaultCollectionMenuContext as api };
