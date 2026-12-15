import { UMB_DOCUMENT_ENTITY_TYPE } from '../entity.js';
import { UMB_EDIT_DOCUMENT_WORKSPACE_PATH_PATTERN } from '../paths.js';
import type { UmbDocumentSearchItemModel } from '../search/types.js';
import type { UmbDocumentItemModel } from './types.js';
import { UmbDocumentItemDataResolver } from './document-item-data-resolver.js';
import { css, customElement, html, ifDefined, nothing, property, state } from '@umbraco-cms/backoffice/external/lit';
import { mergeObservables } from '@umbraco-cms/backoffice/observable-api';
import { createExtensionApiByAlias } from '@umbraco-cms/backoffice/extension-registry';
import { UmbModalRouteRegistrationController } from '@umbraco-cms/backoffice/router';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UMB_CONTENT_SECTION_ALIAS } from '@umbraco-cms/backoffice/content';
import { UMB_SECTION_USER_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/section';
import { UMB_WORKSPACE_MODAL, umbGenerateWorkspaceLink } from '@umbraco-cms/backoffice/workspace';
import type { UUISelectableEvent } from '@umbraco-cms/backoffice/external/uui';
import { UmbDeselectedEvent, UmbSelectedEvent } from '@umbraco-cms/backoffice/event';
import { UmbEntityItemRefFrameMixin } from '@umbraco-cms/backoffice/entity-item';

const ANCESTOR_PATH_OBSERVER_ALIAS = 'umbObserveAncestorPath';

@customElement('umb-document-item-ref')
export class UmbDocumentItemRefElement extends UmbEntityItemRefFrameMixin(UmbLitElement) {
	readonly #item = new UmbDocumentItemDataResolver<UmbDocumentItemModel>(this);
	#ancestorResolvers: Array<UmbDocumentItemDataResolver<UmbDocumentItemModel>> = [];

	@property({ type: Object })
	public set item(value: UmbDocumentItemModel | undefined) {
		this.#item.setData(value);
		this.#setAncestors((value as UmbDocumentSearchItemModel | undefined)?.ancestors);
	}
	public get item(): UmbDocumentItemModel | undefined {
		return this.#item.getData();
	}

	@property({ type: Boolean, reflect: true })
	readonly = false;

	@property({ type: Boolean })
	standalone = false;

	@property({ type: Boolean, attribute: 'select-only', reflect: true })
	selectOnly = false;

	@property({ type: Boolean, reflect: true })
	selectable = false;

	@property({ type: Boolean, reflect: true })
	selected = false;

	@property({ type: Boolean, reflect: true })
	disabled = false;

	@state()
	private _unique = '';

	@state()
	private _name = '';

	@state()
	private _icon = '';

	@state()
	private _isTrashed = false;

	@state()
	private _isDraft = false;

	@state()
	private _editPath = '';

	@state()
	private _ancestorPath = '';

	@state()
	private _userHasSectionAccess = false;

	constructor() {
		super();

		createExtensionApiByAlias(this, UMB_SECTION_USER_PERMISSION_CONDITION_ALIAS, [
			{
				config: {
					match: UMB_CONTENT_SECTION_ALIAS,
				},
				onChange: (permitted: boolean) => {
					this._userHasSectionAccess = permitted;
				},
			},
		]);

		new UmbModalRouteRegistrationController(this, UMB_WORKSPACE_MODAL)
			.addUniquePaths(['unique'])
			.onSetup(() => {
				return { data: { entityType: UMB_DOCUMENT_ENTITY_TYPE, preset: {} }, modal: { isReference: true } };
			})
			.observeRouteBuilder((routeBuilder) => {
				this._editPath = routeBuilder({});
			});

		this.#item.observe(this.#item.unique, (unique) => (this._unique = unique ?? ''));
		this.#item.observe(this.#item.name, (name) => (this._name = name ?? ''));
		this.#item.observe(this.#item.icon, (icon) => (this._icon = icon ?? ''));
		this.#item.observe(this.#item.isTrashed, (isTrashed) => (this._isTrashed = isTrashed ?? false));
		this.#item.observe(this.#item.isDraft, (isDraft) => (this._isDraft = isDraft ?? false));
	}

	protected override get isEntityFrameNavigable() {
		return !this.readonly && !this.selectOnly && !this.disabled && this._userHasSectionAccess && !!this._unique;
	}

	// TODO: Render the path with umb-document-ancestor-path once the ancestors are tree items. [MR]
	#setAncestors(ancestors: Array<UmbDocumentItemModel> | undefined) {
		this.#ancestorResolvers.forEach((resolver) => resolver.destroy());
		this.#ancestorResolvers = (ancestors ?? []).map((ancestor) => {
			const resolver = new UmbDocumentItemDataResolver<UmbDocumentItemModel>(this);
			resolver.setData(ancestor);
			return resolver;
		});

		if (this.#ancestorResolvers.length === 0) {
			this.removeUmbControllerByAlias(ANCESTOR_PATH_OBSERVER_ALIAS);
			this._ancestorPath = '';
			return;
		}

		this.observe(
			mergeObservables(
				this.#ancestorResolvers.map((resolver) => resolver.name),
				(names) => (names.every(Boolean) ? names.join(' / ') : ''),
			),
			(ancestorPath) => (this._ancestorPath = ancestorPath),
			ANCESTOR_PATH_OBSERVER_ALIAS,
		);
	}

	#getLink() {
		if (!this._unique) return;
		return umbGenerateWorkspaceLink({
			pattern: UMB_EDIT_DOCUMENT_WORKSPACE_PATH_PATTERN,
			params: { unique: this._unique },
			routePath: this._editPath,
		});
	}

	#onSelected(event: UUISelectableEvent) {
		event.stopPropagation();
		this.dispatchEvent(new UmbSelectedEvent(this._unique));
	}

	#onDeselected(event: UUISelectableEvent) {
		event.stopPropagation();
		this.dispatchEvent(new UmbDeselectedEvent(this._unique));
	}

	override render() {
		if (!this.item) return nothing;

		const link = this.#getLink();

		return html`
			<uui-ref-node
				name=${this._name}
				href=${ifDefined(link?.href)}
				target=${ifDefined(link?.target)}
				?readonly=${this.readonly || !this._userHasSectionAccess}
				?standalone=${this.standalone}
				?select-only=${this.selectOnly}
				?selectable=${this.selectable}
				?selected=${this.selected}
				?disabled=${this.disabled}
				@selected=${this.#onSelected}
				@deselected=${this.#onDeselected}>
				<slot name="actions" slot="actions"></slot>
				<slot name="detail" slot="detail"></slot>
				${this.#renderIcon()}${this.#renderIsDraft()} ${this.#renderIsTrashed()}
				${this._ancestorPath
					? html`<span slot="detail" class="ancestor-path"><bdi>${this._ancestorPath}</bdi></span>`
					: nothing}
			</uui-ref-node>
			${this.renderEntityFrame()}
		`;
	}

	#renderIcon() {
		if (!this._icon) return nothing;
		return html`<umb-icon slot="icon" name=${this._icon}></umb-icon>`;
	}

	#renderIsTrashed() {
		if (!this._isTrashed) return nothing;
		return html`<uui-tag size="s" slot="tag" color="danger"
			><umb-localize key="content_trashed">Trashed</umb-localize></uui-tag
		>`;
	}

	#renderIsDraft() {
		if (!this._isDraft) return nothing;
		return html`<uui-tag size="s" slot="tag" look="secondary" color="default"
			><umb-localize key="content_draft">Draft</umb-localize></uui-tag
		>`;
	}

	static override readonly styles = [
		...super.styles,
		css`
			.ancestor-path {
				display: block;
				overflow: hidden;
				text-overflow: ellipsis;
				white-space: nowrap;
				direction: rtl;
				text-align: left;
			}
		`,
	];
}

export { UmbDocumentItemRefElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'umb-document-item-ref': UmbDocumentItemRefElement;
	}
}
