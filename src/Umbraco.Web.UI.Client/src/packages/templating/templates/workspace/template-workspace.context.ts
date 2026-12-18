import type { UmbTemplateDetailModel } from '../types.js';
import type { UmbTemplateItemModel, UmbTemplateDetailRepository } from '../repository/index.js';
import { UMB_TEMPLATE_DETAIL_REPOSITORY_ALIAS, UmbTemplateItemRepository } from '../repository/index.js';
import { UMB_TEMPLATE_ENTITY_TYPE } from '../entity.js';
import { UMB_EDIT_TEMPLATE_WORKSPACE_PATH_PATTERN } from '../paths.js';
import { UMB_TEMPLATE_PERMISSION_CREATE, UMB_TEMPLATE_PERMISSION_UPDATE } from '../permissions/constants.js';
import { UMB_TEMPLATE_WORKSPACE_ALIAS } from './manifests.js';
import { UmbTemplateWorkspaceEditorElement } from './template-workspace-editor.element.js';
import type { UmbRoutableWorkspaceContext, UmbSubmittableWorkspaceContext } from '@umbraco-cms/backoffice/workspace';
import {
	UmbEntityNamedDetailWorkspaceContextBase,
	UmbWorkspaceIsNewRedirectController,
	UmbWorkspaceIsNewRedirectControllerAlias,
	UmbEntityDetailWorkspacePermissionBridgeController,
} from '@umbraco-cms/backoffice/workspace';
import { UmbObjectState } from '@umbraco-cms/backoffice/observable-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { IRoutingInfo, PageComponent } from '@umbraco-cms/backoffice/router';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';
import { UMB_SETTINGS_SECTION_PATH } from '@umbraco-cms/backoffice/settings';
import { UMB_SERVER_CONTEXT } from '@umbraco-cms/backoffice/server';

const PRODUCTION_MODE_READ_ONLY_RULE_UNIQUE = 'UMB_PRODUCTION_MODE';

export class UmbTemplateWorkspaceContext
	extends UmbEntityNamedDetailWorkspaceContextBase<UmbTemplateDetailModel, UmbTemplateDetailRepository>
	implements UmbSubmittableWorkspaceContext, UmbRoutableWorkspaceContext
{
	public readonly itemRepository = new UmbTemplateItemRepository(this);

	#masterTemplate = new UmbObjectState<UmbTemplateItemModel | null>(null);
	masterTemplate = this.#masterTemplate.asObservable();

	public readonly alias = this._data.createObservablePartOfCurrent((data) => data?.alias);
	public readonly content = this._data.createObservablePartOfCurrent((data) => data?.content);
	public readonly masterTemplateUnique = this._data.createObservablePartOfCurrent(
		(data) => data?.masterTemplate?.unique,
	);

	#isProductionMode?: boolean;

	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: UMB_TEMPLATE_WORKSPACE_ALIAS,
			entityType: UMB_TEMPLATE_ENTITY_TYPE,
			detailRepositoryAlias: UMB_TEMPLATE_DETAIL_REPOSITORY_ALIAS,
		});

		new UmbEntityDetailWorkspacePermissionBridgeController(this, {
			create: UMB_TEMPLATE_PERMISSION_CREATE,
			update: UMB_TEMPLATE_PERMISSION_UPDATE,
		});

		this.consumeContext(UMB_SERVER_CONTEXT, (context) => {
			if (!context) return;
			this.observe(context.isProductionMode, (isProductionMode) => {
				this.#isProductionMode = isProductionMode;
				this.#applyProductionModeReadOnly();
			});
		});

		this.routes.setRoutes([
			{
				path: 'create/parent/:entityType/:parentUnique',
				component: UmbTemplateWorkspaceEditorElement,
				setup: async (component: PageComponent, info: IRoutingInfo) => {
					const parentEntityType = info.match.params.entityType;
					const parentUnique = info.match.params.parentUnique === 'null' ? null : info.match.params.parentUnique;
					await this.create({ entityType: parentEntityType, unique: parentUnique });

					new UmbWorkspaceIsNewRedirectController(
						this,
						this,
						this.getHostElement().shadowRoot!.querySelector('umb-router-slot')!,
					);
				},
			},
			{
				path: 'edit/:unique',
				component: UmbTemplateWorkspaceEditorElement,
				setup: (component: PageComponent, info: IRoutingInfo): void => {
					this.removeUmbControllerByAlias(UmbWorkspaceIsNewRedirectControllerAlias);
					const unique = info.match.params.unique;
					this.load(unique);
				},
			},
		]);
	}

	protected override _getNavigationParentItemPath(entity: UmbEntityModel | undefined): string | undefined {
		if (!entity?.unique) return UMB_SETTINGS_SECTION_PATH;
		return UMB_EDIT_TEMPLATE_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
	}

	override resetState() {
		super.resetState();
		this.#applyProductionModeReadOnly();
	}

	#applyProductionModeReadOnly() {
		// Read-only until we confirm it's NOT production mode (safe default).
		if (this.#isProductionMode === false) {
			this.readOnlyGuard.removeRule(PRODUCTION_MODE_READ_ONLY_RULE_UNIQUE);
		} else {
			this.readOnlyGuard.addRule({ unique: PRODUCTION_MODE_READ_ONLY_RULE_UNIQUE, permitted: true });
		}
	}

	override async load(unique: string) {
		const response = await super.load(unique);

		// On load we want to set the master template details but not update the layout block in the Razor file.
		// This is because you can still set a layout in code by setting `Layout = "_Layout.cshtml";` in the template file.
		// This gets set automatically if you create a template under a parent, but you don't have to do that, you can
		// just set  the `Layout` property in the Razor template file itself.
		// So even if there's no master template set by there being a parent, there may still be one set in the Razor
		// code, and we shouldn't overwrite it.
		await this.setMasterTemplate(response.data?.masterTemplate?.unique ?? null, false);

		return response;
	}

	async create(parent: UmbEntityModel) {
		const data = await this.createScaffold({
			parent,
			preset: {
				masterTemplate: parent.unique ? { unique: parent.unique } : null,
			},
		});

		// On create set or reset the master template depending on whether the template is being created under a parent.
		// This is important to reset when a new template is created so the UI reflects the correct state.
		await this.setMasterTemplate(parent.unique, true);

		return data;
	}

	setAlias(value: string) {
		this._data.updateCurrent({ alias: value });
	}

	setContent(value: string) {
		this._data.updateCurrent({ content: value });
	}

	getLayoutBlockRegexPattern() {
		return new RegExp('(@{[\\s\\S][^if]*?Layout\\s*?=\\s*?)("[^"]*?"|null)(;[\\s\\S]*?})', 'gi');
	}

	getHasLayoutBlock() {
		return this.getData()?.content ? this.getLayoutBlockRegexPattern().test(this.getData()?.content as string) : false;
	}

	async setMasterTemplate(unique: string | null, updateLayoutBlock: boolean) {
		if (unique === null) {
			this.#masterTemplate.setValue(null);
		} else {
			// We need the whole template model if the unique id is provided
			const { data } = await this.itemRepository.requestItems([unique]);
			if (data) {
				this.#masterTemplate.setValue(data[0]);
			}
		}

		if (updateLayoutBlock) {
			this.#updateMasterTemplateLayoutBlock();
			this._data.updateCurrent({ masterTemplate: unique ? { unique } : null });
		}

		return unique;
	}

	#updateMasterTemplateLayoutBlock = () => {
		const currentContent = this._data.getCurrent()?.content;
		const newMasterTemplateAlias = this.#masterTemplate?.getValue()?.alias;
		const hasLayoutBlock = this.getHasLayoutBlock();

		if (this.#masterTemplate.getValue() === null && hasLayoutBlock && currentContent) {
			const newString = currentContent.replace(this.getLayoutBlockRegexPattern(), `$1null$3`);
			this.setContent(newString);
			return;
		}

		//if has layout block in the content
		if (hasLayoutBlock && currentContent) {
			const string = currentContent.replace(
				this.getLayoutBlockRegexPattern(),
				`$1"${newMasterTemplateAlias}.cshtml"$3`,
			);
			this.setContent(string);
			return;
		}

		//if no layout block in the content insert it at the beginning
		const string = `@{
	Layout = "${newMasterTemplateAlias}.cshtml";
}
${currentContent}`;
		this.setContent(string);
	};
}

export { UmbTemplateWorkspaceContext as api };
