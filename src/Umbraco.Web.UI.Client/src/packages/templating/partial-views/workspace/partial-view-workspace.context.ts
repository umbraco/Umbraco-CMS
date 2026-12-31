import type { UmbPartialViewDetailModel } from '../types.js';
import { UMB_PARTIAL_VIEW_ENTITY_TYPE, UMB_PARTIAL_VIEW_FOLDER_ENTITY_TYPE } from '../entity.js';
import type { UmbPartialViewDetailRepository } from '../repository/index.js';
import { UMB_PARTIAL_VIEW_DETAIL_REPOSITORY_ALIAS } from '../constants.js';
import { UMB_EDIT_PARTIAL_VIEW_WORKSPACE_PATH_PATTERN } from '../paths.js';
import { UMB_EDIT_PARTIAL_VIEW_FOLDER_WORKSPACE_PATH_PATTERN } from '../tree/folder/workspace/paths.js';
import { UMB_PARTIAL_VIEW_PERMISSION_CREATE, UMB_PARTIAL_VIEW_PERMISSION_UPDATE } from '../permissions/constants.js';
import { UmbPartialViewWorkspaceEditorElement } from './partial-view-workspace-editor.element.js';
import { UMB_PARTIAL_VIEW_WORKSPACE_ALIAS } from './manifests.js';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type {
	UmbEntityDetailWorkspaceContextCreateArgs,
	UmbRoutableWorkspaceContext,
	UmbSubmittableWorkspaceContext,
} from '@umbraco-cms/backoffice/workspace';
import {
	UmbEntityNamedDetailWorkspaceContextBase,
	UmbWorkspaceIsNewRedirectController,
	UmbEntityDetailWorkspacePermissionBridgeController,
} from '@umbraco-cms/backoffice/workspace';
import { tryExecute } from '@umbraco-cms/backoffice/resources';
import { PartialViewService } from '@umbraco-cms/backoffice/external/backend-api';
import type { IRoutingInfo, PageComponent } from '@umbraco-cms/backoffice/router';
import { UmbServerFileRenameWorkspaceRedirectController } from '@umbraco-cms/backoffice/server-file-system';
import { UMB_SETTINGS_SECTION_PATH } from '@umbraco-cms/backoffice/settings';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';
import { UMB_SERVER_CONTEXT } from '@umbraco-cms/backoffice/server';

const PRODUCTION_MODE_READ_ONLY_RULE_UNIQUE = 'UMB_PRODUCTION_MODE';

export interface UmbPartialViewWorkspaceContextCreateArgs extends UmbEntityDetailWorkspaceContextCreateArgs<UmbPartialViewDetailModel> {
	snippet: { unique: string } | null;
}

export class UmbPartialViewWorkspaceContext
	extends UmbEntityNamedDetailWorkspaceContextBase<
		UmbPartialViewDetailModel,
		UmbPartialViewDetailRepository,
		UmbPartialViewWorkspaceContextCreateArgs
	>
	implements UmbSubmittableWorkspaceContext, UmbRoutableWorkspaceContext
{
	public readonly content = this._data.createObservablePartOfCurrent((data) => data?.content);

	#isProductionMode?: boolean;

	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: UMB_PARTIAL_VIEW_WORKSPACE_ALIAS,
			entityType: UMB_PARTIAL_VIEW_ENTITY_TYPE,
			detailRepositoryAlias: UMB_PARTIAL_VIEW_DETAIL_REPOSITORY_ALIAS,
		});

		new UmbEntityDetailWorkspacePermissionBridgeController(this, {
			create: UMB_PARTIAL_VIEW_PERMISSION_CREATE,
			update: UMB_PARTIAL_VIEW_PERMISSION_UPDATE,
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
				path: 'create/parent/:entityType/:parentUnique/snippet/:snippetId',
				component: UmbPartialViewWorkspaceEditorElement,
				setup: async (component: PageComponent, info: IRoutingInfo) => {
					const parentEntityType = info.match.params.entityType;
					const parentUnique = info.match.params.parentUnique === 'null' ? null : info.match.params.parentUnique;
					const snippetId = info.match.params.snippetId;
					this.#onCreate({
						parent: { entityType: parentEntityType, unique: parentUnique },
						snippet: { unique: snippetId },
					});
				},
			},
			{
				path: 'create/parent/:entityType/:parentUnique',
				component: UmbPartialViewWorkspaceEditorElement,
				setup: async (component: PageComponent, info: IRoutingInfo) => {
					const parentEntityType = info.match.params.entityType;
					const parentUnique = info.match.params.parentUnique === 'null' ? null : info.match.params.parentUnique;
					this.#onCreate({
						parent: { entityType: parentEntityType, unique: parentUnique },
						snippet: null,
					});
				},
			},
			{
				path: 'edit/:unique',
				component: UmbPartialViewWorkspaceEditorElement,
				setup: (component: PageComponent, info: IRoutingInfo) => {
					const unique = info.match.params.unique;
					this.load(unique);

					new UmbServerFileRenameWorkspaceRedirectController(
						this,
						this,
						this.getHostElement().shadowRoot!.querySelector('umb-router-slot')!,
					);
				},
			},
		]);
	}

	protected override _getNavigationParentItemPath(entity: UmbEntityModel | undefined): string | undefined {
		if (!entity?.unique) return UMB_SETTINGS_SECTION_PATH;
		if (entity.entityType === UMB_PARTIAL_VIEW_FOLDER_ENTITY_TYPE) {
			return UMB_EDIT_PARTIAL_VIEW_FOLDER_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
		}
		return UMB_EDIT_PARTIAL_VIEW_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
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

	#onCreate = async (args: UmbPartialViewWorkspaceContextCreateArgs) => {
		await this.createScaffold(args);

		new UmbWorkspaceIsNewRedirectController(
			this,
			this,
			this.getHostElement().shadowRoot!.querySelector('umb-router-slot')!,
		);
	};

	setContent(value: string) {
		this._data.updateCurrent({ content: value });
	}

	override async createScaffold(args: UmbPartialViewWorkspaceContextCreateArgs) {
		let snippetContent = '';

		if (args.snippet?.unique) {
			const { data: snippet } = await this.#getSnippet(args.snippet.unique);
			snippetContent = snippet?.content || '';
		}

		const argsWithPreset = { ...args, preset: { content: snippetContent } };

		return super.createScaffold(argsWithPreset);
	}

	#getSnippet(unique: string) {
		return tryExecute(
			this,
			PartialViewService.getPartialViewSnippetById({
				path: { id: unique },
			}),
		);
	}
}

export { UmbPartialViewWorkspaceContext as api };
