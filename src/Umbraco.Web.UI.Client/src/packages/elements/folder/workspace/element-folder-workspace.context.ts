import { UMB_ELEMENT_FOLDER_REPOSITORY_ALIAS } from '../repository/constants.js';
import type { UmbElementFolderRepository } from '../repository/index.js';
import { UMB_ELEMENT_FOLDER_ENTITY_TYPE } from '../../entity.js';
import {
	UMB_ELEMENT_FOLDER_PERMISSION_CREATE,
	UMB_ELEMENT_FOLDER_PERMISSION_UPDATE,
} from '../../permissions/constants.js';
import type { UmbElementFolderModel } from '../types.js';
import { UMB_ELEMENT_RECYCLE_BIN_ROOT_WORKSPACE_PATH } from '../../recycle-bin/root/workspace/constants.js';
import { UMB_ELEMENT_FOLDER_WORKSPACE_ALIAS } from './constants.js';
import { UMB_EDIT_ELEMENT_FOLDER_WORKSPACE_PATH_PATTERN } from './paths.js';
import { UmbElementFolderWorkspaceEditorElement } from './element-folder-editor.element.js';
import {
	UmbEntityDetailWorkspacePermissionBridgeController,
	UmbEntityNamedDetailWorkspaceContextBase,
} from '@umbraco-cms/backoffice/workspace';
import { UMB_LIBRARY_SECTION_PATH } from '@umbraco-cms/backoffice/library';
import type { IRoutingInfo, PageComponent } from '@umbraco-cms/backoffice/router';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';
import type { UmbRoutableWorkspaceContext, UmbSubmittableWorkspaceContext } from '@umbraco-cms/backoffice/workspace';

export class UmbElementFolderWorkspaceContext
	extends UmbEntityNamedDetailWorkspaceContextBase<UmbElementFolderModel, UmbElementFolderRepository>
	implements UmbSubmittableWorkspaceContext, UmbRoutableWorkspaceContext
{
	readonly isTrashed = this._data.createObservablePartOfCurrent((data) => data?.isTrashed);

	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: UMB_ELEMENT_FOLDER_WORKSPACE_ALIAS,
			entityType: UMB_ELEMENT_FOLDER_ENTITY_TYPE,
			detailRepositoryAlias: UMB_ELEMENT_FOLDER_REPOSITORY_ALIAS,
		});

		new UmbEntityDetailWorkspacePermissionBridgeController(this, {
			create: UMB_ELEMENT_FOLDER_PERMISSION_CREATE,
			update: UMB_ELEMENT_FOLDER_PERMISSION_UPDATE,
		});

		this.routes.setRoutes([
			{
				path: 'edit/:unique',
				component: UmbElementFolderWorkspaceEditorElement,
				setup: (component: PageComponent, info: IRoutingInfo) => {
					const unique = info.match.params.unique;
					this.load(unique);
				},
			},
		]);
	}

	protected override _getNavigationParentItemPath(entity: UmbEntityModel | undefined): string | undefined {
		if (!entity?.unique) {
			return this._data.getCurrent()?.isTrashed
				? UMB_ELEMENT_RECYCLE_BIN_ROOT_WORKSPACE_PATH
				: UMB_LIBRARY_SECTION_PATH;
		}
		return UMB_EDIT_ELEMENT_FOLDER_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
	}
}

export { UmbElementFolderWorkspaceContext as api };
