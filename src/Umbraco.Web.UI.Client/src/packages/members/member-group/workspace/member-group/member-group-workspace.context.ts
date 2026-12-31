import type { UmbMemberGroupDetailModel } from '../../types.js';
import { UMB_MEMBER_GROUP_ENTITY_TYPE } from '../../entity.js';
import { UMB_MEMBER_GROUP_DETAIL_REPOSITORY_ALIAS } from '../../constants.js';
import { UMB_MEMBER_GROUP_ROOT_WORKSPACE_PATH, UMB_EDIT_MEMBER_GROUP_WORKSPACE_PATH_PATTERN } from '../../paths.js';
import { UMB_MEMBER_GROUP_PERMISSION_CREATE, UMB_MEMBER_GROUP_PERMISSION_UPDATE } from '../../permissions/constants.js';
import { UMB_MEMBER_GROUP_WORKSPACE_ALIAS } from './constants.js';
import { UmbMemberGroupWorkspaceEditorElement } from './member-group-workspace-editor.element.js';
import {
	type UmbSubmittableWorkspaceContext,
	UmbWorkspaceIsNewRedirectController,
	type UmbRoutableWorkspaceContext,
	UmbEntityNamedDetailWorkspaceContextBase,
	UmbEntityDetailWorkspacePermissionBridgeController,
} from '@umbraco-cms/backoffice/workspace';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UMB_USER_GROUP_ROOT_ENTITY_TYPE } from '@umbraco-cms/backoffice/user-group';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';

export class UmbMemberGroupWorkspaceContext
	extends UmbEntityNamedDetailWorkspaceContextBase<UmbMemberGroupDetailModel>
	implements UmbSubmittableWorkspaceContext, UmbRoutableWorkspaceContext
{
	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: UMB_MEMBER_GROUP_WORKSPACE_ALIAS,
			entityType: UMB_MEMBER_GROUP_ENTITY_TYPE,
			detailRepositoryAlias: UMB_MEMBER_GROUP_DETAIL_REPOSITORY_ALIAS,
		});

		new UmbEntityDetailWorkspacePermissionBridgeController(this, {
			create: UMB_MEMBER_GROUP_PERMISSION_CREATE,
			update: UMB_MEMBER_GROUP_PERMISSION_UPDATE,
		});

		this.routes.setRoutes([
			{
				path: 'create',
				component: UmbMemberGroupWorkspaceEditorElement,
				setup: async () => {
					await this.createScaffold({ parent: { entityType: UMB_USER_GROUP_ROOT_ENTITY_TYPE, unique: null } });

					new UmbWorkspaceIsNewRedirectController(
						this,
						this,
						this.getHostElement().shadowRoot!.querySelector('umb-router-slot')!,
					);
				},
			},
			{
				path: 'edit/:unique',
				component: UmbMemberGroupWorkspaceEditorElement,
				setup: (_component, info) => {
					const unique = info.match.params.unique;
					this.load(unique);
				},
			},
		]);
	}

	protected override _getNavigationParentItemPath(entity: UmbEntityModel | undefined): string | undefined {
		if (!entity?.unique) return UMB_MEMBER_GROUP_ROOT_WORKSPACE_PATH;
		return UMB_EDIT_MEMBER_GROUP_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
	}
}

export { UmbMemberGroupWorkspaceContext as api };
