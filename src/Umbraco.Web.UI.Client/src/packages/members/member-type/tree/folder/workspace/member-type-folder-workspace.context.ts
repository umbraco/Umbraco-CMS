import { UMB_MEMBER_TYPE_FOLDER_ENTITY_TYPE } from '../../../entity.js';
import { UMB_MEMBER_TYPE_FOLDER_REPOSITORY_ALIAS } from '../constants.js';
import type { UmbMemberTypeFolderRepository } from '../repository/index.js';
import { UMB_MEMBER_TYPE_ROOT_WORKSPACE_PATH } from '../../../paths.js';
import {
	UMB_MEMBER_TYPE_PERMISSION_CREATE,
	UMB_MEMBER_TYPE_PERMISSION_UPDATE,
} from '../../../permissions/constants.js';
import { UMB_EDIT_MEMBER_TYPE_FOLDER_WORKSPACE_PATH_PATTERN } from './paths.js';
import { UMB_MEMBER_TYPE_FOLDER_WORKSPACE_ALIAS } from './constants.js';
import { UmbMemberTypeFolderWorkspaceEditorElement } from './member-type-folder-editor.element.js';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import {
	UmbEntityNamedDetailWorkspaceContextBase,
	type UmbRoutableWorkspaceContext,
	type UmbSubmittableWorkspaceContext,
	UmbEntityDetailWorkspacePermissionBridgeController,
} from '@umbraco-cms/backoffice/workspace';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';
import type { IRoutingInfo, PageComponent } from '@umbraco-cms/backoffice/router';
import type { UmbFolderModel } from '@umbraco-cms/backoffice/tree';

export class UmbMemberTypeFolderWorkspaceContext
	extends UmbEntityNamedDetailWorkspaceContextBase<UmbFolderModel, UmbMemberTypeFolderRepository>
	implements UmbSubmittableWorkspaceContext, UmbRoutableWorkspaceContext
{
	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: UMB_MEMBER_TYPE_FOLDER_WORKSPACE_ALIAS,
			entityType: UMB_MEMBER_TYPE_FOLDER_ENTITY_TYPE,
			detailRepositoryAlias: UMB_MEMBER_TYPE_FOLDER_REPOSITORY_ALIAS,
		});

		new UmbEntityDetailWorkspacePermissionBridgeController(this, {
			create: UMB_MEMBER_TYPE_PERMISSION_CREATE,
			update: UMB_MEMBER_TYPE_PERMISSION_UPDATE,
		});

		this.routes.setRoutes([
			{
				path: 'edit/:unique',
				component: UmbMemberTypeFolderWorkspaceEditorElement,
				setup: (component: PageComponent, info: IRoutingInfo) => {
					const unique = info.match.params.unique;
					this.load(unique);
				},
			},
		]);
	}

	protected override _getNavigationParentItemPath(entity: UmbEntityModel | undefined): string | undefined {
		if (!entity?.unique) return UMB_MEMBER_TYPE_ROOT_WORKSPACE_PATH;
		return UMB_EDIT_MEMBER_TYPE_FOLDER_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
	}
}

export { UmbMemberTypeFolderWorkspaceContext as api };
