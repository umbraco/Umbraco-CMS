import { UmbBlockRteEntryContext } from '../../context/block-rte-entry.context.js';
import { UMB_BLOCK_RTE } from '../../constants.js';
import type { UmbBlockRteLayoutModel } from '../../types.js';
import { css, customElement, html, nothing, property, when, state } from '@umbraco-cms/backoffice/external/lit';
import { renderHiddenUfm, renderUfm } from '@umbraco-cms/backoffice/ufm';
import { stringOrStringArrayContains } from '@umbraco-cms/backoffice/utils';
import { UmbDataPathBlockElementDataQuery } from '@umbraco-cms/backoffice/block';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UmbObserveValidationStateController } from '@umbraco-cms/backoffice/validation';
import type {
	ManifestBlockEditorCustomView,
	UmbBlockEditorCustomViewProperties,
} from '@umbraco-cms/backoffice/block-custom-view';
import type { UmbExtensionElementInitializer } from '@umbraco-cms/backoffice/extension-api';
import type { UmbPropertyEditorUiElement } from '@umbraco-cms/backoffice/property-editor';
import type { UmbUfmResolvedEvent } from '@umbraco-cms/backoffice/ufm';

import '../ref-rte-block/index.js';
import '../unsupported-rte-block/index.js';
import '../../../block/action/block-action-list.element.js';

/**
 * @class UmbBlockRteEntryElement
 */
@customElement('umb-rte-block')
export class UmbBlockRteEntryElement extends UmbLitElement implements UmbPropertyEditorUiElement {
	@property({ type: String, attribute: 'data-content-key', reflect: true })
	public set contentKey(value: string | undefined) {
		if (!value) return;
		this._contentKey = value;
		this.#context.setContentKey(value);

		new UmbObserveValidationStateController(
			this,
			`$.contentData[${UmbDataPathBlockElementDataQuery({ key: value })}]`,
			(hasMessages) => {
				this._contentInvalid = hasMessages;
				this._blockViewProps.contentInvalid = hasMessages;
			},
			'observeMessagesForContent',
		);
	}
	public get contentKey(): string | undefined {
		return this._contentKey;
	}
	private _contentKey: string | undefined;

	readonly #context = new UmbBlockRteEntryContext(this);

	@state()
	private _showContentEdit = false;

	@state()
	private _label = '';

	@state()
	private _icon?: string;

	@state()
	private _exposed?: boolean;

	@state()
	private _showActions?: boolean;

	@state()
	private _contentTypeAlias?: string;

	/** Reflects whether the block's content type is no longer registered. Set internally by context — do not set externally. */
	@property({ type: Boolean, attribute: 'unsupported', reflect: true })
	unsupported?: boolean;

	@state()
	private _contentTypeName?: string;

	@state()
	private _isReadOnly = false;

	// TODO: consumed by <umb-entity-frame> label, landing in a follow-up PR; add `@state()` when used in render [LK]
	private _name?: string;

	@state()
	private _blockViewProps: UmbBlockEditorCustomViewProperties<UmbBlockRteLayoutModel> = {
		contentKey: undefined!,
		config: { showContentEdit: false, showSettingsEdit: false },
	}; // Set to undefined cause it will be set before we render.

	// 'content-invalid' attribute is used for styling purpose.
	@property({ type: Boolean, attribute: 'content-invalid', reflect: true })
	// eslint-disable-next-line @typescript-eslint/naming-convention
	_contentInvalid?: boolean;

	// 'settings-invalid' attribute is used for styling purpose.
	@property({ type: Boolean, attribute: 'settings-invalid', reflect: true })
	// eslint-disable-next-line @typescript-eslint/naming-convention
	_settingsInvalid?: boolean;

	#updateBlockViewProps(incoming: Partial<UmbBlockEditorCustomViewProperties<UmbBlockRteLayoutModel>>) {
		this._blockViewProps = { ...this._blockViewProps, ...incoming };
		this.requestUpdate('_blockViewProps');
	}

	constructor() {
		super();

		// We do not have index for RTE Blocks at the moment.
		this.#context.setIndex(0);

		this.#observeBlockViewProps();

		this.observe(this.#context.actionsVisibility, (showActions) => (this._showActions = showActions), null);
		this.observe(this.#context.name, (name) => (this._name = name), null);

		// Data props:
		this.observe(
			this.#context.layout,
			(layout) => {
				this.#updateBlockViewProps({ layout });
			},
			null,
		);

		this.#observeData();

		this.observe(
			this.#context.settingsKey,
			(settingsKey) => {
				this.removeUmbControllerByAlias('observeMessagesForSettings');
				if (settingsKey) {
					// Observe settings validation state:
					new UmbObserveValidationStateController(
						this,
						`$.settingsData[${UmbDataPathBlockElementDataQuery({ key: settingsKey })}]`,
						(hasMessages) => {
							this._settingsInvalid = hasMessages;
							this._blockViewProps.settingsInvalid = hasMessages;
						},
						'observeMessagesForSettings',
					);
				}
			},
			null,
		);

		this.observe(
			this.#context.workspaceEditContentPath,
			(path) => {
				this.#updateBlockViewProps({ config: { ...this._blockViewProps.config!, editContentPath: path } });
			},
			null,
		);
		this.observe(
			this.#context.workspaceEditSettingsPath,
			(path) => {
				this.#updateBlockViewProps({ config: { ...this._blockViewProps.config!, editSettingsPath: path } });
			},
			null,
		);
		this.observe(
			this.#context.readOnlyGuard.permitted,
			(isReadOnly) => {
				this._isReadOnly = isReadOnly;
				this.#updateBlockViewProps({ readonly: isReadOnly });
			},
			null,
		);
	}

	#observeBlockViewProps() {
		this.observe(
			this.#context.showContentEdit,
			(showContentEdit) => {
				this._showContentEdit = showContentEdit;
				this.#updateBlockViewProps({ config: { ...this._blockViewProps.config!, showContentEdit } });
			},
			null,
		);
		this.observe(
			this.#context.settingsElementTypeKey,
			(key) => {
				this.#updateBlockViewProps({ config: { ...this._blockViewProps.config!, showSettingsEdit: !!key } });
			},
			null,
		);
		this.observe(this.#context.contentElementTypeAlias, (alias) => (this._contentTypeAlias = alias), null);
		this.observe(this.#context.contentElementTypeName, (name) => (this._contentTypeName = name), null);
		this.observe(
			this.#context.blockType,
			(blockType) => {
				this.#updateBlockViewProps({ blockType });
			},
			null,
		);
		this.observe(this.#context.index, (index) => this.#updateBlockViewProps({ index }), null);
		this.observe(
			this.#context.label,
			(label) => {
				this.#updateBlockViewProps({ label });
				this._label = label;
			},
			null,
		);
		this.observe(
			this.#context.contentElementTypeIcon,
			(icon) => {
				this.#updateBlockViewProps({ icon });
				this._icon = icon;
			},
			null,
		);
		this.observe(
			this.#context.hasExpose,
			(exposed) => {
				this.#updateBlockViewProps({ unpublished: !exposed });
				this._exposed = exposed;
			},
			null,
		);
		this.observe(
			this.#context.unsupported,
			(unsupported) => {
				if (unsupported === undefined) return;
				this.#updateBlockViewProps({ unsupported });
				this.unsupported = unsupported;
			},
			null,
		);
	}

	async #observeData() {
		this.observe(
			await this.#context.contentValues(),
			(content) => {
				this.#updateBlockViewProps({ content });
			},
			null,
		);
		this.observe(
			await this.#context.settingsValues(),
			(settings) => {
				this.#updateBlockViewProps({ settings });
			},
			null,
		);
	}

	override connectedCallback() {
		super.connectedCallback();
		this.setAttribute('contenteditable', 'false');
	}

	readonly #filterBlockCustomViews = (manifest: ManifestBlockEditorCustomView) => {
		if (this.unsupported) {
			return false;
		}

		const elementTypeAlias = this._contentTypeAlias ?? '';
		const isForBlockEditor =
			!manifest.forBlockEditor || stringOrStringArrayContains(manifest.forBlockEditor, UMB_BLOCK_RTE);
		const isForContentTypeAlias =
			!manifest.forContentTypeAlias || stringOrStringArrayContains(manifest.forContentTypeAlias, elementTypeAlias);
		return isForBlockEditor && isForContentTypeAlias;
	};

	readonly #expose = () => {
		if (this._showContentEdit) {
			this.#context.edit();
		} else {
			this.#context.expose();
		}
	};

	readonly #onUfmResolved = (event: UmbUfmResolvedEvent) => {
		this.#context.setName(event.detail.text);
	};

	get #blockValue() {
		return {
			...this._blockViewProps.content,
			$settings: this._blockViewProps.settings,
			$index: this._blockViewProps.index,
		};
	}

	#renderUfm() {
		return renderUfm(this._label, this.#blockValue, this.#onUfmResolved, 'name');
	}

	#renderHiddenUfm() {
		return renderHiddenUfm(this._label, this.#blockValue, this.#onUfmResolved);
	}

	readonly #extensionSlotRenderMethod = (ext: UmbExtensionElementInitializer<ManifestBlockEditorCustomView>) => {
		ext.component?.setAttribute('part', 'component');
		return when(
			this._exposed || this._isReadOnly,
			() => html`${this.#renderHiddenUfm()}${ext.component}`,
			() => html`
				${this.#renderHiddenUfm()}
				<div>
					${ext.component}
					<umb-block-overlay-expose-button
						.contentTypeName=${this._contentTypeName}
						@click=${this.#expose}></umb-block-overlay-expose-button>
				</div>
			`,
		);
	};

	#renderBlock() {
		return when(
			this.contentKey && (this._contentTypeAlias || this.unsupported),
			() => html`
				<div>
					<umb-extension-slot
						type="blockEditorCustomView"
						default-element="umb-ref-rte-block"
						.renderMethod=${this.#extensionSlotRenderMethod}
						.fallbackRenderMethod=${this.#renderBuiltinBlockView}
						.props=${this._blockViewProps}
						.filter=${this.#filterBlockCustomViews}
						single></umb-extension-slot>
					${this.#renderActionBar()}
					${when(
						!this._showContentEdit && this._contentInvalid,
						() => html`<uui-badge attention color="invalid" label="Invalid content">!</uui-badge>`,
					)}
				</div>
			`,
		);
	}

	#renderActionBar() {
		if (!this._showActions) return nothing;
		return html`<umb-block-action-list id="actions" block-editor=${UMB_BLOCK_RTE}></umb-block-action-list>`;
	}

	#renderUnsupportedBlock() {
		return html`<umb-unsupported-rte-block></umb-unsupported-rte-block>`;
	}

	readonly #renderBuiltinBlockView = () => {
		if (this.unsupported) {
			return this.#renderUnsupportedBlock();
		}
		return this.#renderRefBlock();
	};

	#renderRefBlock() {
		return html`
			<umb-ref-rte-block
				.icon=${this._icon}
				.index=${this._blockViewProps.index}
				.unpublished=${!this._exposed}
				.content=${this._blockViewProps.content}
				.settings=${this._blockViewProps.settings}
				.config=${this._blockViewProps.config}
				>${this.#renderUfm()}</umb-ref-rte-block
			>
		`;
	}

	override render() {
		return this.#renderBlock();
	}

	static override readonly styles = [
		css`
			:host {
				position: relative;
				display: block;
				user-select: all;
				user-drag: auto;
				white-space: nowrap;

				--umb-block-entry-actions-opacity: 0;
			}

			:host([settings-invalid]),
			:host([content-invalid]),
			:host(:hover),
			:host(:focus-within) {
				--umb-block-entry-actions-opacity: 1;
			}

			:host::after {
				content: '';
				position: absolute;
				z-index: 1;
				pointer-events: none;
				inset: 0;
				border: 1px solid transparent;
				border-radius: var(--uui-border-radius);

				transition: border-color 240ms ease-in;
			}

			:host([settings-invalid])::after,
			:host([content-invalid])::after {
				border-color: var(--uui-color-invalid);
			}

			:host(.ProseMirror-selectednode) {
				--uui-color-default-contrast: initial;
				outline: 3px solid var(--uui-color-focus);
			}

			umb-extension-slot::part(component) {
				position: relative;
				z-index: 0;
			}

			#actions {
				position: absolute;
				top: var(--uui-size-2);
				inset-inline-end: var(--uui-size-2);
				opacity: var(--umb-block-entry-actions-opacity, 0);
				transition: opacity 120ms;
				z-index: 1;
			}

			uui-badge {
				z-index: 2;
			}

			:host([drag-placeholder]) {
				opacity: 0.2;
			}
		`,
	];
}

export default UmbBlockRteEntryElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-rte-block': UmbBlockRteEntryElement;
	}
}
