import { UMB_DOCUMENT_TYPE_WORKSPACE_CONTEXT } from '../../document-type-workspace.context-token.js';
import './document-type-history-cleanup.element.js';
import type { UmbDocumentTypeHistoryCleanupElement } from './document-type-history-cleanup.element.js';
import { UmbDocumentTypeConfigurationRepository } from '../../../../configuration/configuration.repository.js';
import type { UmbDocumentTypeCleanupConfigurationModel } from '../../../../configuration/types.js';
import type { UmbDocumentTypeCleanupModel } from '../../../../types.js';
import {
	css,
	html,
	customElement,
	state,
	when,
	nothing,
	type PropertyValues,
} from '@umbraco-cms/backoffice/external/lit';
import type { UmbChangeEvent } from '@umbraco-cms/backoffice/event';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import type { UUIToggleElement } from '@umbraco-cms/backoffice/external/uui';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import type { UmbWorkspaceViewElement } from '@umbraco-cms/backoffice/workspace';

@customElement('umb-document-type-workspace-view-settings')
export class UmbDocumentTypeWorkspaceViewSettingsElement extends UmbLitElement implements UmbWorkspaceViewElement {
	#workspaceContext?: typeof UMB_DOCUMENT_TYPE_WORKSPACE_CONTEXT.TYPE;

	@state()
	private _variesByCulture?: boolean;

	@state()
	private _variesBySegment?: boolean;

	@state()
	private _isElement?: boolean;

	@state()
	private _cleanup?: UmbDocumentTypeCleanupModel;

	@state()
	private _cleanupConfiguration?: UmbDocumentTypeCleanupConfigurationModel;

	@state()
	private _useSegments?: boolean;

	@state()
	private _allowedInLibrary?: boolean;

	@state()
	private _isReadOnly = false;

	#configurationRepository = new UmbDocumentTypeConfigurationRepository(this);
	#cleanupConfigurationAlias?: string;
	#cleanupConfigurationTimer?: ReturnType<typeof setTimeout>;

	constructor() {
		super();

		this.consumeContext(UMB_DOCUMENT_TYPE_WORKSPACE_CONTEXT, (documentTypeContext) => {
			this.#workspaceContext = documentTypeContext;
			this.#observeDocumentType();
		});
	}

	protected override async firstUpdated(_changedProperties: PropertyValues): Promise<void> {
		super.firstUpdated(_changedProperties);
		// TODO: cache this request
		const { data } = await this.#configurationRepository.requestConfiguration();

		if (data) {
			this._useSegments = data.useSegments;
		}
	}

	#observeDocumentType() {
		if (!this.#workspaceContext) return;
		this.observe(
			this.#workspaceContext.variesByCulture,
			(variesByCulture) => (this._variesByCulture = variesByCulture),
		);
		this.observe(
			this.#workspaceContext.variesBySegment,
			(variesBySegment) => (this._variesBySegment = variesBySegment),
		);
		this.observe(this.#workspaceContext.isElement, (isElement) => (this._isElement = isElement));

		this.observe(
			this.#workspaceContext.allowedInLibrary,
			(allowedInLibrary) => (this._allowedInLibrary = allowedInLibrary),
		);

		this.observe(this.#workspaceContext.cleanup, (cleanup) => (this._cleanup = cleanup));
		this.observe(this.#workspaceContext.alias, (alias) => this.#requestCleanupConfiguration(alias));

		this.observe(
			this.#workspaceContext.readOnlyGuard.permitted,
			(isReadOnly) => (this._isReadOnly = isReadOnly ?? false),
			'_observeIsReadOnly',
		);
	}

	#requestCleanupConfiguration(alias: string | undefined) {
		clearTimeout(this.#cleanupConfigurationTimer);
		if (alias !== this.#cleanupConfigurationAlias) {
			this._cleanupConfiguration = this._cleanupConfiguration && { ...this._cleanupConfiguration, configured: {} };
		}
		this.#cleanupConfigurationAlias = alias;
		if (!alias) {
			this._cleanupConfiguration = undefined;
			return;
		}

		this.#cleanupConfigurationTimer = setTimeout(async () => {
			const { data } = await this.#configurationRepository.requestCleanupConfiguration(alias);
			if (this.#cleanupConfigurationAlias !== alias) return;
			this._cleanupConfiguration = data;
		}, 300);
	}

	override disconnectedCallback() {
		super.disconnectedCallback();
		clearTimeout(this.#cleanupConfigurationTimer);
	}

	override render() {
		return html`
			<uui-box headline="Data variations">
				<umb-property-layout
					alias="VaryByCulture"
					label=${this.localize.term('contentTypeEditor_cultureVariantHeading')}>
					<div slot="description">
						<umb-localize key="contentTypeEditor_cultureVariantDescription"
							>Allow editors to create content of different languages.</umb-localize
						>
					</div>
					<div slot="editor">
						<uui-toggle
							?checked=${this._variesByCulture}
							?readonly=${this._isReadOnly}
							@change=${(e: CustomEvent) => {
								this.#workspaceContext?.setVariesByCulture((e.target as UUIToggleElement).checked);
							}}
							label=${this.localize.term('contentTypeEditor_cultureVariantLabel')}></uui-toggle>
					</div>
				</umb-property-layout>

				${this.#renderVaryBySegmentProperty()}

				<umb-property-layout alias="ElementType" label=${this.localize.term('contentTypeEditor_elementHeading')}>
					<div slot="description">
						<umb-localize key="contentTypeEditor_elementDescription"
							>An Element Type is used for content instances in Property Editors, like the Block Editors.</umb-localize
						>
					</div>
					<div slot="editor">
						<uui-toggle
							?checked=${this._isElement}
							?readonly=${this._isReadOnly}
							@change=${(e: CustomEvent) => {
								this.#workspaceContext?.setIsElement((e.target as UUIToggleElement).checked);
							}}
							label=${this.localize.term('contentTypeEditor_elementType')}></uui-toggle>
					</div>
				</umb-property-layout>
			</uui-box>

			<uui-box headline=${this.localize.term('contentTypeEditor_historyCleanupHeading')}>
				<umb-property-layout
					alias="HistoryCleanup"
					label=${this.localize.term('contentTypeEditor_historyCleanupHeading')}>
					<div slot="description">
						<umb-localize key="contentTypeEditor_historyCleanupDescription"
							>Allow overriding the global history cleanup settings.</umb-localize
						>
					</div>
					<div slot="editor">
						${when(
							this._isElement && !this._allowedInLibrary,
							() => html`
								<div class="info-message">
									<umb-localize key="contentTypeEditor_elementTypeOnlyAllowedInLibrarySupport">
										This is only applicable for an Element Type that is allowed in the Library.
									</umb-localize>
								</div>
							`,
							() =>
								html`<umb-document-type-history-cleanup
									.value=${this._cleanup ?? { preventCleanup: false }}
									.configuration=${this._cleanupConfiguration}
									?readonly=${this._isReadOnly}
									@change=${(event: UmbChangeEvent) =>
										this.#workspaceContext?.setCleanup(
											(event.target as UmbDocumentTypeHistoryCleanupElement).value,
										)}></umb-document-type-history-cleanup>`,
						)}
					</div>
				</umb-property-layout>
			</uui-box>
		`;
	}

	#renderVaryBySegmentProperty() {
		if (!this._useSegments) return nothing;

		return html`
			<umb-property-layout
				alias="VaryBySegments"
				label=${this.localize.term('contentTypeEditor_segmentVariantHeading')}>
				<div slot="description">
					<umb-localize key="contentTypeEditor_segmentVariantDescription"
						>Allow editors to segment their content.</umb-localize
					>
				</div>
				<div slot="editor">
					<uui-toggle
						?checked=${this._variesBySegment}
						?readonly=${this._isReadOnly}
						@change=${(e: CustomEvent) => {
							this.#workspaceContext?.setVariesBySegment((e.target as UUIToggleElement).checked);
						}}
						label=${this.localize.term('contentTypeEditor_segmentVariantLabel')}></uui-toggle>
				</div>
			</umb-property-layout>
		`;
	}

	static override styles = [
		UmbTextStyles,
		css`
			:host {
				display: block;
				margin: var(--uui-size-layout-1);
				padding-bottom: var(--uui-size-layout-1); // To enforce some distance to the bottom of the scroll-container.
			}
			uui-box {
				margin-top: var(--uui-size-layout-1);
			}

			uui-label,
			umb-property-editor-ui-number {
				display: block;
			}

			// TODO: is this necessary?
			uui-toggle {
				display: flex;
			}

			.info-message {
				color: var(--uui-color-text-alt);
				font-style: italic;
			}
		`,
	];
}

export default UmbDocumentTypeWorkspaceViewSettingsElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-document-type-workspace-view-settings': UmbDocumentTypeWorkspaceViewSettingsElement;
	}
}
