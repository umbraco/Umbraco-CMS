import type { UmbMemberTypeDetailModel } from '../types.js';
import {
	UMB_MEMBER_TYPE_DETAIL_REPOSITORY_ALIAS,
	UMB_MEMBER_TYPE_ENTITY_TYPE,
	UMB_MEMBER_TYPE_FOLDER_ENTITY_TYPE,
} from '../index.js';
import { UMB_MEMBER_TYPE_ROOT_WORKSPACE_PATH, UMB_EDIT_MEMBER_TYPE_WORKSPACE_PATH_PATTERN } from '../paths.js';
import { UMB_EDIT_MEMBER_TYPE_FOLDER_WORKSPACE_PATH_PATTERN } from '../tree/folder/workspace/paths.js';
import { UMB_MEMBER_TYPE_PERMISSION_CREATE, UMB_MEMBER_TYPE_PERMISSION_UPDATE } from '../permissions/constants.js';
import { UmbMemberTypeWorkspaceEditorElement } from './member-type-workspace-editor.element.js';
import { UMB_MEMBER_TYPE_WORKSPACE_ALIAS } from './constants.js';
import {
	type UmbRoutableWorkspaceContext,
	UmbWorkspaceIsNewRedirectController,
	UmbEntityDetailWorkspacePermissionBridgeController,
} from '@umbraco-cms/backoffice/workspace';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import {
	type UmbContentTypeWorkspaceContext,
	UmbContentTypeWorkspaceContextBase,
} from '@umbraco-cms/backoffice/content-type';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';

type EntityDetailModel = UmbMemberTypeDetailModel;
export class UmbMemberTypeWorkspaceContext
	extends UmbContentTypeWorkspaceContextBase<EntityDetailModel>
	implements UmbContentTypeWorkspaceContext<EntityDetailModel>, UmbRoutableWorkspaceContext
{
	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: UMB_MEMBER_TYPE_WORKSPACE_ALIAS,
			entityType: UMB_MEMBER_TYPE_ENTITY_TYPE,
			detailRepositoryAlias: UMB_MEMBER_TYPE_DETAIL_REPOSITORY_ALIAS,
		});

		new UmbEntityDetailWorkspacePermissionBridgeController(this, {
			create: UMB_MEMBER_TYPE_PERMISSION_CREATE,
			update: UMB_MEMBER_TYPE_PERMISSION_UPDATE,
		});

		this.routes.setRoutes([
			{
				path: 'create/parent/:parentEntityType/:parentUnique',
				component: UmbMemberTypeWorkspaceEditorElement,
				setup: async (_component, info) => {
					const parentEntityType = info.match.params.parentEntityType;
					const parentUnique = info.match.params.parentUnique === 'null' ? null : info.match.params.parentUnique;
					const parent: UmbEntityModel = { entityType: parentEntityType, unique: parentUnique };
					await this.createScaffold({ parent });

					new UmbWorkspaceIsNewRedirectController(
						this,
						this,
						this.getHostElement().shadowRoot!.querySelector('umb-router-slot')!,
					);
				},
			},
			{
				path: 'edit/:unique',
				component: UmbMemberTypeWorkspaceEditorElement,
				setup: (_component, info) => {
					const unique = info.match.params.unique;
					this.load(unique);
				},
			},
		]);
	}

	protected override _getNavigationParentItemPath(entity: UmbEntityModel | undefined): string | undefined {
		if (!entity?.unique) return UMB_MEMBER_TYPE_ROOT_WORKSPACE_PATH;
		if (entity.entityType === UMB_MEMBER_TYPE_FOLDER_ENTITY_TYPE) {
			return UMB_EDIT_MEMBER_TYPE_FOLDER_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
		}
		return UMB_EDIT_MEMBER_TYPE_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
	}
}

export { UmbMemberTypeWorkspaceContext as api };
