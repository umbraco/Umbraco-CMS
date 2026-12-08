import type { UmbContentRollbackRepository } from '../rollback-repository.interface.js';
import type { UmbContentDetailModel } from '../../types.js';
import type { UmbContentRollbackModalData, UmbContentRollbackModalValue } from './types.js';
import {
	diffWords,
	UMB_DATE_TIME_FORMAT_OPTIONS,
	UmbPaginationManager,
	type UmbDiffChange,
} from '@umbraco-cms/backoffice/utils';
import { css, customElement, html, nothing, repeat, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import { UmbUserItemRepository } from '@umbraco-cms/backoffice/user';
import {
	UMB_PROPERTY_DATASET_CONTEXT,
	UmbPropertyValueDiffController,
	type UmbPropertyValueDiffModel,
} from '@umbraco-cms/backoffice/property';
import type { UUIPaginationEvent, UUISelectEvent, UUISelectOption } from '@umbraco-cms/backoffice/external/uui';
import { UMB_APP_LANGUAGE_CONTEXT, UmbLanguageItemRepository } from '@umbraco-cms/backoffice/language';
import { UMB_ENTITY_CONTEXT } from '@umbraco-cms/backoffice/entity';
import { UmbVariantId } from '@umbraco-cms/backoffice/variant';
import { UMB_ACTION_EVENT_CONTEXT } from '@umbraco-cms/backoffice/action';
import { UmbEntityUpdatedEvent, UmbRequestReloadStructureForEntityEvent } from '@umbraco-cms/backoffice/entity-action';
import { createExtensionApiByAlias } from '@umbraco-cms/backoffice/extension-registry';
import type { UmbDetailRepository } from '@umbraco-cms/backoffice/repository';
import { UMB_PROPERTY_STRUCTURE_WORKSPACE_CONTEXT } from '@umbraco-cms/backoffice/content-type';

/** The comparison of one property: as text, and by part when asked for. */
type UmbRollbackPropertyDiff = { alias: string; diff: Array<UmbDiffChange>; parts?: UmbPropertyValueDiffModel };

type ContentVersion = {
	id: string;
	date: string;
	user: string;
	isCurrentDraftVersion: boolean;
	isCurrentlyPublishedVersion: boolean;
	preventCleanup: boolean;
};

@customElement('umb-content-rollback-modal')
export class UmbContentRollbackModalElement extends UmbModalBaseElement<
	UmbContentRollbackModalData,
	UmbContentRollbackModalValue
> {
	@state()
	private _versions: Array<ContentVersion> = [];

	@state()
	private _selectedVersion?: {
		date: string;
		name: string;
		user: string;
		id: string;
		properties: {
			alias: string;
			value: string;
		}[];
	};

	@state()
	private _selectedCulture: string | null = null;

	@state()
	private _isInvariant = true;

	@state()
	private _availableVariants: Array<UUISelectOption> = [];

	@state()
	private _diffs: Array<UmbRollbackPropertyDiff> = [];

	@state()
	private _showDiff = false;

	@state()
	private _diffByPart = false;

	@state()
	private _currentPageNumber = 1;

	@state()
	private _totalPages = 1;

	#rollbackRepository?: UmbContentRollbackRepository;
	#userItemRepository = new UmbUserItemRepository(this);
	#pagination = new UmbPaginationManager();
	#valueDiff = new UmbPropertyValueDiffController(this);
	// Counts the comparisons started and dropped, so that a comparison finishing after that is not shown.
	#diffGeneration = 0;
	// Whether `_diffs` holds the comparisons by part.
	#diffsByPart = false;
	#propertyStructure?: typeof UMB_PROPERTY_STRUCTURE_WORKSPACE_CONTEXT.TYPE;

	#currentDocument: UmbContentDetailModel | undefined;
	#currentAppCulture: string | undefined;
	#currentDatasetCulture: string | undefined;

	constructor() {
		super();

		this.#pagination.setPageSize(20);
		this.observe(this.#pagination.currentPage, (number) => (this._currentPageNumber = number), null);
		this.observe(this.#pagination.totalPages, (number) => (this._totalPages = number), null);

		this.consumeContext(UMB_PROPERTY_DATASET_CONTEXT, (instance) => {
			this.#currentDatasetCulture = instance?.getVariantId().culture ?? undefined;
			this.#selectCulture();
		});

		this.consumeContext(UMB_PROPERTY_STRUCTURE_WORKSPACE_CONTEXT, (instance) => {
			this.#propertyStructure = instance;
		});

		this.consumeContext(UMB_APP_LANGUAGE_CONTEXT, (instance) => {
			this.#currentAppCulture = instance?.getAppCulture();
			this.#selectCulture();
		});

		this.consumeContext(UMB_ENTITY_CONTEXT, async (instance) => {
			if (!instance) return;

			const unique = instance.getUnique();

			if (!unique) {
				throw new Error('Entity unique is not set');
			}

			if (!this.data?.detailRepositoryAlias) {
				throw new Error('detailRepositoryAlias is not configured in the modal data.');
			}

			if (!this.data?.rollbackRepositoryAlias) {
				throw new Error('rollbackRepositoryAlias is not configured in the modal data.');
			}

			const detailRepository = await createExtensionApiByAlias<UmbDetailRepository<UmbContentDetailModel>>(
				this,
				this.data!.detailRepositoryAlias,
			);

			const { data } = await detailRepository.requestByUnique(unique);
			if (!data) return;

			this.#currentDocument = data;
			const itemVariants = this.#currentDocument?.variants ?? [];

			// A document is culture invariant when none of its variants carry a culture. It may still hold
			// several variants, as any segment adds one.
			this._isInvariant = itemVariants.every((variant) => new UmbVariantId(variant.culture).isCultureInvariant());
			this.#selectCulture();

			const cultures = itemVariants.map((x) => x.culture).filter((x) => x !== null) as Array<string>;
			const { data: languageItems } = await new UmbLanguageItemRepository(this).requestItems(cultures);

			if (languageItems) {
				this._availableVariants = languageItems.map((language) => {
					return {
						name: language.name,
						value: language.unique,
						selected: language.unique === this._selectedCulture,
					};
				});
			} else {
				this._availableVariants = [];
			}

			this.#rollbackRepository = await createExtensionApiByAlias<UmbContentRollbackRepository>(
				this,
				this.data!.rollbackRepositoryAlias,
			);

			void this.#requestVersions();
		});
	}

	#selectCulture() {
		const contextCulture = this.#currentDatasetCulture ?? this.#currentAppCulture ?? null;
		this._selectedCulture = this._isInvariant ? null : contextCulture;
	}

	async #requestVersions() {
		if (!this.#currentDocument?.unique) {
			throw new Error('Entity unique is not set');
		}

		if (!this.#rollbackRepository) {
			throw new Error('Rollback repository is not set');
		}

		const { data } = await this.#rollbackRepository.requestVersionsByEntityId(
			this.#currentDocument.unique,
			this._selectedCulture ?? undefined,
			this.#pagination.getSkip(),
			this.#pagination.getPageSize(),
		);
		if (!data) return;

		this.#pagination.setTotalItems(data.total);

		const tempItems: Array<ContentVersion> = [];

		const uniqueUserIds = [...new Set(data?.items.map((item) => item.user.id))];

		const { data: userItems } = await this.#userItemRepository.requestItems(uniqueUserIds);

		data?.items.forEach((item) => {
			tempItems.push({
				date: item.versionDate,
				user:
					userItems?.find((user) => user.unique === item.user.id)?.name || this.localize.term('general_unknownUser'),
				isCurrentDraftVersion: item.isCurrentDraftVersion,
				isCurrentlyPublishedVersion: item.isCurrentPublishedVersion,
				id: item.id,
				preventCleanup: item.preventCleanup,
			});
		});

		this._versions = tempItems;

		if (this._selectedVersion) return;

		const id = tempItems.find((item) => item.isCurrentlyPublishedVersion && !item.isCurrentDraftVersion)?.id;

		if (id) {
			void this.#selectVersion(id);
		}
	}

	async #selectVersion(id: string) {
		const version = this._versions.find((item) => item.id === id);

		this.#invalidateDiffs();
		if (!version) {
			this._selectedVersion = undefined;
			return;
		}

		if (!this.#rollbackRepository) {
			throw new Error('Rollback repository is not set');
		}

		const { data } = await this.#rollbackRepository.requestVersionById(id);

		if (!data) {
			this._selectedVersion = undefined;
			return;
		}

		this._selectedVersion = {
			date: version.date,
			user: version.user,
			name: data.variants.find((x) => x.culture === this._selectedCulture)?.name || data.variants[0].name,
			id: data.id,
			properties: data.values
				// When invariant, culture is undefined or null. Segment values are overrides of the default
				// segment value, so only the default segment is shown here.
				.filter((x) => (x.culture === this._selectedCulture || !x.culture) && !x.segment)
				.map((value) => {
					return {
						alias: value.alias,
						value: value.value as string,
					};
				}),
		};

		if (this._showDiff) {
			await this.#setDiffs();
		}
	}

	async #onRollback() {
		if (!this._selectedVersion) return;

		if (!this.#rollbackRepository) {
			throw new Error('Rollback repository is not set');
		}

		const id = this._selectedVersion.id;
		const culture = this._selectedCulture ?? undefined;

		const { error } = await this.#rollbackRepository.rollback(id, culture);
		if (error) return;

		const unique = this.#currentDocument?.unique;
		const entityType = this.#currentDocument?.entityType;

		if (!unique || !entityType) {
			throw new Error('Entity unique or entity type is not set');
		}

		const actionEventContext = await this.getContext(UMB_ACTION_EVENT_CONTEXT);
		if (!actionEventContext) {
			throw new Error('Action event context not found');
		}

		const reloadStructureEvent = new UmbRequestReloadStructureForEntityEvent({ unique, entityType });
		actionEventContext.dispatchEvent(reloadStructureEvent);

		const entityUpdatedEvent = new UmbEntityUpdatedEvent({ unique, entityType });
		actionEventContext.dispatchEvent(entityUpdatedEvent);

		this.value = {};

		this.modalContext?.submit();
	}

	#onCancel() {
		this.modalContext?.reject();
	}

	#onVersionClicked(id: string) {
		void this.#selectVersion(id);
	}

	async #onPreventCleanup(event: Event, id: string, preventCleanup: boolean) {
		event.preventDefault();
		event.stopImmediatePropagation();
		if (!this.#rollbackRepository) {
			throw new Error('Rollback repository is not set');
		}

		await this.#rollbackRepository.setPreventCleanup(id, preventCleanup);

		const version = this._versions.find((item) => item.id === id);
		if (!version) return;

		version.preventCleanup = preventCleanup;
		this.requestUpdate('_versions');
	}

	#onChangeCulture(event: UUISelectEvent) {
		const value = event.target.value;

		this._selectedCulture = value.toString();
		this._selectedVersion = undefined;
		this.#invalidateDiffs();
		this.#pagination.setCurrentPageNumber(1);
		void this.#requestVersions();
	}

	#onPageChange(event: UUIPaginationEvent) {
		this.#pagination.setCurrentPageNumber(event.target.current);
		void this.#requestVersions();
	}

	#onToggleDiff(event: Event) {
		const checkbox = event.target as HTMLInputElement;
		this._showDiff = checkbox.checked;

		// If we have toggled on and have a selected version, immediately show the diff.
		if (this._showDiff && this._selectedVersion) {
			void this.#setDiffs();
		}
	}

	#onToggleDiffByPart(event: Event) {
		this._diffByPart = (event.target as HTMLInputElement).checked;
		// The comparison by part is only made when asked for.
		if (this.#needsDiffsByPart()) {
			void this.#setDiffs();
		}
	}

	#needsDiffsByPart(): boolean {
		if (!this._diffByPart || this.#diffsByPart) return false;
		return this._showDiff && !!this._selectedVersion;
	}

	#trimQuotes(str: string): string {
		return str.replace(/^['"]|['"]$/g, '');
	}

	#getPlainValue(alias: string): string {
		if (alias === 'name') {
			return this._selectedVersion?.name ?? '';
		}
		const prop = this._selectedVersion?.properties.find((x) => x.alias === alias);
		return prop ? this.#trimQuotes(JSON.stringify(prop.value)) : '';
	}

	#renderCultureSelect() {
		return html`
			<uui-select
				id="language-select"
				@change=${this.#onChangeCulture}
				.options=${this._availableVariants}></uui-select>
		`;
	}

	#renderVersions() {
		if (!this._versions.length) {
			return html`<uui-box headline=${this.localize.term('rollback_versions')}><umb-localize key="rollback_noVersionsAvailableMessage">No versions available</umb-localize></uui-box>`;
		}

		return html` <uui-box id="versions-box" headline=${this.localize.term('rollback_versions')}>
			${repeat(
				this._versions,
				(item) => item.id,
				(item) => {
					if (item.isCurrentDraftVersion) {
						return html`
							<div class="rollback-item draft">
								<div>
									${this.#renderVersionDetails(item)}
									<p>${this.localize.term('rollback_currentDraftVersion')}</p>
								</div>
							</div>
						`;
					}

					return html`
						<div
							@click=${() => this.#onVersionClicked(item.id)}
							@keydown=${() => {}}
							class="rollback-item ${this._selectedVersion?.id === item.id ? 'active' : ''}">
							<div>
								${this.#renderVersionDetails(item)}
								<p>${item.isCurrentlyPublishedVersion ? this.localize.term('rollback_currentPublishedVersion') : ''}</p>
							</div>
							<uui-button
								look="secondary"
								@click=${(event: Event) => this.#onPreventCleanup(event, item.id, !item.preventCleanup)}
								label=${item.preventCleanup
									? this.localize.term('contentTypeEditor_historyCleanupEnableCleanup')
									: this.localize.term('contentTypeEditor_historyCleanupPreventCleanup')}></uui-button>
						</div>
					`;
				},
			)}
			${this.#renderPagination()}</uui-box
		>`;
	}

	#renderVersionDetails(item: ContentVersion) {
		return html`
			<p class="rollback-item-date">
				<umb-localize-date date="${item.date}" .options=${UMB_DATE_TIME_FORMAT_OPTIONS}></umb-localize-date>
			</p>
			<p>${item.user}</p>
		`;
	}

	#renderPagination() {
		if (this._totalPages <= 1) return nothing;
		return html`
			<uui-pagination
				.current=${this._currentPageNumber}
				.total=${this._totalPages}
				firstlabel=${this.localize.term('general_first')}
				previouslabel=${this.localize.term('general_previous')}
				nextlabel=${this.localize.term('general_next')}
				lastlabel=${this.localize.term('general_last')}
				@change=${this.#onPageChange}></uui-pagination>
		`;
	}

	/** Clears the comparisons, and drops those still being made. */
	#invalidateDiffs() {
		this.#diffGeneration++;
		this._diffs = [];
		this.#diffsByPart = false;
	}

	async #setDiffs() {
		const version = this._selectedVersion;
		if (!version) return;
		const culture = this._selectedCulture;
		const byPart = this._diffByPart;
		const generation = ++this.#diffGeneration;

		// When invariant, culture is undefined or null. Segment values are overrides of the default segment
		// value, so only the default segment is diffed.
		const currentPropertyValues = this.#currentDocument?.values.filter(
			(x) => (x.culture === culture || !x.culture) && !x.segment,
		);
		const currentName = this.#currentDocument?.variants.find((x) => x.culture === culture)?.name;
		if (!currentPropertyValues || !currentName) {
			console.error('Rollback: the current document is not loaded, so it cannot be compared.');
			return;
		}

		const diffs = await Promise.all(
			version.properties.flatMap((item) => {
				const draftValue = currentPropertyValues.find((x) => x.alias === item.alias);
				if (!draftValue) return [];
				return [this.#diffProperty(item, draftValue, culture, byPart)];
			}),
		);

		// The comparisons were dropped meanwhile: another version, culture or comparison was asked for.
		if (generation !== this.#diffGeneration) return;
		this._diffs = [{ alias: 'name', diff: diffWords(currentName, version.name) }, ...diffs];
		this.#diffsByPart = byPart;
	}

	async #diffProperty(
		item: { alias: string; value: unknown },
		draftValue: UmbContentDetailModel['values'][number],
		culture: string | null,
		byPart: boolean,
	): Promise<UmbRollbackPropertyDiff> {
		const diff = diffWords(
			this.#trimQuotes(JSON.stringify(draftValue.value)),
			this.#trimQuotes(JSON.stringify(item.value)),
		);
		if (!byPart) return { alias: item.alias, diff };
		let dataTypeUnique: string | undefined;
		try {
			const propertyType = await this.#propertyStructure?.structure.getPropertyStructureByAlias(item.alias);
			dataTypeUnique = propertyType?.dataType.unique;
		} catch {
			// The property is then compared without the configuration of its editor.
		}
		// Falls back to comparing as text when the editor's comparison fails.
		const parts = await this.#valueDiff.diff({
			before: draftValue.value,
			after: item.value,
			editorAlias: draftValue.editorAlias,
			dataTypeUnique,
			culture,
		});
		return { alias: item.alias, diff, parts };
	}

	#renderSelectedVersion() {
		if (!this._selectedVersion)
			return html`
				<uui-box id="box-right" style="display: flex; align-items: center; justify-content: center;"
					><umb-localize key="rollback_noSelectedVersionMessage">No selected version</umb-localize></uui-box
				>
			`;

		// Build list of property aliases to display (name + all properties)
		const propertyAliases = ['name', ...this._selectedVersion.properties.map((p) => p.alias)];

		return html`
			<uui-box headline=${this.currentVersionHeader} id="box-right">
				<uui-toggle
					label=${this.localize.term('rollback_showDiff')}
					@change=${this.#onToggleDiff}
					.checked=${this._showDiff}></uui-toggle>
				${this._showDiff
					? html`<uui-toggle
								label=${this.localize.term('rollback_diffByPart')}
								@change=${this.#onToggleDiffByPart}
								.checked=${this._diffByPart}></uui-toggle>
							<p>${this.localize.htmlString('#rollback_diffHelp')}</p>`
					: nothing}
				<uui-table>
					<uui-table-column style="width: 0"></uui-table-column>
					<uui-table-column></uui-table-column>

					<uui-table-head>
						<uui-table-head-cell>${this.localize.term('general_alias')}</uui-table-head-cell>
						<uui-table-head-cell>${this.localize.term('general_value')}</uui-table-head-cell>
					</uui-table-head>
					${repeat(
						propertyAliases,
						(alias) => alias,
						(alias) => {
							const diff = this._diffs.find((x) => x?.alias === alias);
							return html`
								<uui-table-row>
									<uui-table-cell>${alias}</uui-table-cell>
									<uui-table-cell> ${this.#renderValue(alias, diff)} </uui-table-cell>
								</uui-table-row>
							`;
						},
					)}
				</uui-table>
			</uui-box>
		`;
	}

	#renderValue(alias: string, diff: UmbRollbackPropertyDiff | undefined) {
		if (!this._showDiff || !diff) return this.#getPlainValue(alias);
		if (this._diffByPart && diff.parts) {
			return html`<umb-property-value-diff .diff=${diff.parts}></umb-property-value-diff>`;
		}
		return diff.diff.map((part) =>
			part.added
				? html`<span class="diff-added">${part.value}</span>`
				: part.removed
					? html`<span class="diff-removed">${part.value}</span>`
					: part.value,
		);
	}

	get currentVersionHeader() {
		return (
			this.localize.date(this._selectedVersion?.date ?? new Date(), UMB_DATE_TIME_FORMAT_OPTIONS) +
			' - ' +
			this._selectedVersion?.user
		);
	}

	override render() {
		return html`
			<umb-body-layout headline=${this.localize.term('actions_rollback')}>
				<div id="main">
					<uui-scroll-container id="box-left">
						${this._availableVariants.length
							? html`
									<uui-box id="language-box" headline=${this.localize.term('general_language')}>
										${this.#renderCultureSelect()}
									</uui-box>
								`
							: nothing}
						${this.#renderVersions()}
					</uui-scroll-container>
					${this.#renderSelectedVersion()}
				</div>
				<umb-footer-layout slot="footer">
					<uui-button
						slot="actions"
						look="secondary"
						@click=${this.#onCancel}
						label=${this.localize.term('general_cancel')}></uui-button>
					<uui-button
						slot="actions"
						look="primary"
						@click=${this.#onRollback}
						label=${this.localize.term('actions_rollback')}
						?disabled=${!this._selectedVersion}></uui-button>
				</umb-footer-layout>
			</umb-body-layout>
		`;
	}

	static override styles = [
		UmbTextStyles,
		css`
			:host {
				color: var(--uui-color-text);
			}

			#language-box {
				margin-bottom: var(--uui-size-space-2);
			}

			#language-select {
				width: 100%;
			}

			uui-table {
				--uui-table-cell-padding: var(--uui-size-space-1) var(--uui-size-space-4);
				margin-top: var(--uui-size-space-5);
			}
			uui-table-head-cell:first-child {
				border-top-left-radius: var(--uui-border-radius);
			}
			uui-table-head-cell:last-child {
				border-top-right-radius: var(--uui-border-radius);
			}
			uui-table-head-cell {
				background-color: var(--uui-color-surface-alt);
			}
			uui-table-head-cell:last-child,
			uui-table-cell:last-child {
				border-right: 1px solid var(--uui-color-border);
			}
			uui-table-head-cell,
			uui-table-cell {
				border-top: 1px solid var(--uui-color-border);
				border-left: 1px solid var(--uui-color-border);
			}
			uui-table-row:last-child uui-table-cell {
				border-bottom: 1px solid var(--uui-color-border);
			}
			uui-table-row:last-child uui-table-cell:last-child {
				border-bottom-right-radius: var(--uui-border-radius);
			}
			uui-table-row:last-child uui-table-cell:first-child {
				border-bottom-left-radius: var(--uui-border-radius);
			}

			.diff-added,
			ins {
				background-color: #00c43e63;
			}
			.diff-removed,
			del {
				background-color: #ff35356a;
			}
			.rollback-item {
				position: relative;
				display: flex;
				justify-content: space-between;
				align-items: center;
				padding: var(--uui-size-space-5);
				cursor: pointer;
			}
			.rollback-item.draft {
				cursor: default;
			}
			.rollback-item::after {
				content: '';
				position: absolute;
				inset: 2px;
				display: block;
				border: 2px solid transparent;
				pointer-events: none;
			}
			.rollback-item.active::after,
			.rollback-item:not(.draft):hover::after {
				border-color: var(--uui-color-selected);
			}
			.rollback-item:not(.active):hover::after {
				opacity: 0.5;
			}
			.rollback-item p {
				margin: 0;
				opacity: 0.5;
			}
			p.rollback-item-date {
				opacity: 1;
			}
			.rollback-item uui-button {
				white-space: nowrap;
			}

			#main {
				display: flex;
				gap: var(--uui-size-space-5);
				width: 100%;
				height: 100%;
			}

			#versions-box {
				--uui-box-default-padding: 0;
			}

			#versions-box uui-pagination {
				display: block;
				padding: var(--uui-size-space-5);
			}

			#box-left {
				max-width: 500px;
				flex: 1;
				height: 100%;
			}

			#box-right {
				flex: 1;
				overflow: auto;
				height: 100%;
			}
		`,
	];
}

export default UmbContentRollbackModalElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-content-rollback-modal': UmbContentRollbackModalElement;
	}
}
