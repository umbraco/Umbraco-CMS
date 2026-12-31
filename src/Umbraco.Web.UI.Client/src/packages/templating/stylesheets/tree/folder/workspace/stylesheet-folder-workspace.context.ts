import { UMB_STYLESHEET_FOLDER_REPOSITORY_ALIAS, type UmbStylesheetFolderRepository } from '../repository/index.js';
import { UMB_STYLESHEET_FOLDER_ENTITY_TYPE } from '../../../entity.js';
import { UMB_STYLESHEET_PERMISSION_CREATE, UMB_STYLESHEET_PERMISSION_UPDATE } from '../../../permissions/constants.js';
import { UMB_EDIT_STYLESHEET_FOLDER_WORKSPACE_PATH_PATTERN } from './paths.js';
import { UMB_STYLESHEET_FOLDER_WORKSPACE_ALIAS } from './constants.js';
import { UmbStylesheetFolderWorkspaceEditorElement } from './stylesheet-folder-workspace-editor.element.js';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import {
	UmbEntityNamedDetailWorkspaceContextBase,
	type UmbRoutableWorkspaceContext,
	type UmbSubmittableWorkspaceContext,
	UmbEntityDetailWorkspacePermissionBridgeController,
} from '@umbraco-cms/backoffice/workspace';
import type { IRoutingInfo, PageComponent } from '@umbraco-cms/backoffice/router';
import type { UmbFolderModel } from '@umbraco-cms/backoffice/tree';
import { UMB_SETTINGS_SECTION_PATH } from '@umbraco-cms/backoffice/settings';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';

export class UmbStylesheetFolderWorkspaceContext
	extends UmbEntityNamedDetailWorkspaceContextBase<UmbFolderModel, UmbStylesheetFolderRepository>
	implements UmbSubmittableWorkspaceContext, UmbRoutableWorkspaceContext
{
	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: UMB_STYLESHEET_FOLDER_WORKSPACE_ALIAS,
			entityType: UMB_STYLESHEET_FOLDER_ENTITY_TYPE,
			detailRepositoryAlias: UMB_STYLESHEET_FOLDER_REPOSITORY_ALIAS,
		});

		new UmbEntityDetailWorkspacePermissionBridgeController(this, {
			create: UMB_STYLESHEET_PERMISSION_CREATE,
			update: UMB_STYLESHEET_PERMISSION_UPDATE,
		});

		this.routes.setRoutes([
			{
				path: 'edit/:unique',
				component: UmbStylesheetFolderWorkspaceEditorElement,
				setup: (component: PageComponent, info: IRoutingInfo) => {
					const unique = info.match.params.unique;
					this.load(unique);
				},
			},
		]);
	}

	protected override _getNavigationParentItemPath(entity: UmbEntityModel | undefined): string | undefined {
		if (!entity?.unique) return UMB_SETTINGS_SECTION_PATH;
		return UMB_EDIT_STYLESHEET_FOLDER_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
	}
}

export { UmbStylesheetFolderWorkspaceContext as api };
