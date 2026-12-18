import { UMB_DOCUMENT_BLUEPRINT_ENTITY_TYPE } from '../entity.js';
import { UMB_EDIT_BLUEPRINT_DOCUMENT_WORKSPACE_PATH_PATTERN } from '../paths.js';
import type { UmbDocumentBlueprintItemModel } from '../repository/item/types.js';
import type { UmbDocumentBlueprintReferenceModel } from '../reference/types.js';
import { createExtensionApiByAlias } from '@umbraco-cms/backoffice/extension-registry';
import { customElement, html, ifDefined, nothing, property, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UmbModalRouteRegistrationController } from '@umbraco-cms/backoffice/router';
import { UMB_SECTION_USER_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/section';
import { UMB_SETTINGS_SECTION_ALIAS } from '@umbraco-cms/backoffice/settings';
import { UMB_WORKSPACE_MODAL, umbGenerateWorkspaceLink } from '@umbraco-cms/backoffice/workspace';

type UmbDocumentBlueprintItemRefModel = UmbDocumentBlueprintItemModel | UmbDocumentBlueprintReferenceModel;

@customElement('umb-document-blueprint-item-ref')
export class UmbDocumentBlueprintItemRefElement extends UmbLitElement {
	@property({ type: Object })
	item?: UmbDocumentBlueprintItemRefModel;

	@property({ type: Boolean })
	readonly = false;

	@property({ type: Boolean })
	standalone = false;

	@state()
	private _editPath = '';

	@state()
	private _userHasSectionAccess = false;

	constructor() {
		super();

		createExtensionApiByAlias(this, UMB_SECTION_USER_PERMISSION_CONDITION_ALIAS, [
			{
				config: {
					match: UMB_SETTINGS_SECTION_ALIAS,
				},
				onChange: (permitted: boolean) => {
					this._userHasSectionAccess = permitted;
				},
			},
		]);

		new UmbModalRouteRegistrationController(this, UMB_WORKSPACE_MODAL)
			.addUniquePaths(['unique'])
			.onSetup(() => {
				return { data: { entityType: UMB_DOCUMENT_BLUEPRINT_ENTITY_TYPE, preset: {} } };
			})
			.observeRouteBuilder((routeBuilder) => {
				this._editPath = routeBuilder({});
			});
	}

	#getLink(item: UmbDocumentBlueprintItemRefModel) {
		if (!item.unique) return;
		return umbGenerateWorkspaceLink({
			pattern: UMB_EDIT_BLUEPRINT_DOCUMENT_WORKSPACE_PATH_PATTERN,
			params: { unique: item.unique },
			routePath: this._editPath,
		});
	}

	override render() {
		if (!this.item) return nothing;

		const link = this.#getLink(this.item);

		return html`
			<uui-ref-node
				name=${this.item.name}
				detail=${this.localize.term('blueprints_itemRefDetail')}
				href=${ifDefined(link?.href)}
				target=${ifDefined(link?.target)}
				?readonly=${this.readonly || !this._userHasSectionAccess}
				?standalone=${this.standalone}>
				<slot name="actions" slot="actions"></slot>
				${this.#renderIcon(this.item)}
			</uui-ref-node>
		`;
	}

	#renderIcon(item: UmbDocumentBlueprintItemRefModel) {
		if (!item.documentType.icon) return nothing;
		return html`<umb-icon slot="icon" name=${item.documentType.icon}></umb-icon>`;
	}
}

export { UmbDocumentBlueprintItemRefElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'umb-document-blueprint-item-ref': UmbDocumentBlueprintItemRefElement;
	}
}
