import { UmbLanguageDetailRepository } from '../../repository/index.js';
import { UMB_LANGUAGE_DETAIL_REPOSITORY_ALIAS } from '../../constants.js';
import type { UmbLanguageDetailModel } from '../../types.js';
import { UMB_LANGUAGE_ENTITY_TYPE, UMB_LANGUAGE_ROOT_ENTITY_TYPE } from '../../entity.js';
import { UMB_EDIT_LANGUAGE_WORKSPACE_PATH_PATTERN } from '../../paths.js';
import { UMB_LANGUAGE_ROOT_WORKSPACE_PATH } from '../language-root/paths.js';
import { UMB_LANGUAGE_PERMISSION_CREATE, UMB_LANGUAGE_PERMISSION_UPDATE } from '../../permissions/constants.js';
import { UmbLanguageWorkspaceEditorElement } from './language-workspace-editor.element.js';
import { UMB_LANGUAGE_WORKSPACE_ALIAS } from './constants.js';
import {
	type UmbSubmittableWorkspaceContext,
	UmbWorkspaceIsNewRedirectController,
	type UmbRoutableWorkspaceContext,
	UmbWorkspaceIsNewRedirectControllerAlias,
	UmbEntityNamedDetailWorkspaceContextBase,
	UmbEntityDetailWorkspacePermissionBridgeController,
} from '@umbraco-cms/backoffice/workspace';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';

export class UmbLanguageWorkspaceContext
	extends UmbEntityNamedDetailWorkspaceContextBase<UmbLanguageDetailModel, UmbLanguageDetailRepository>
	implements UmbSubmittableWorkspaceContext, UmbRoutableWorkspaceContext
{
	public readonly repository: UmbLanguageDetailRepository = new UmbLanguageDetailRepository(this);

	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: UMB_LANGUAGE_WORKSPACE_ALIAS,
			entityType: UMB_LANGUAGE_ENTITY_TYPE,
			detailRepositoryAlias: UMB_LANGUAGE_DETAIL_REPOSITORY_ALIAS,
		});

		new UmbEntityDetailWorkspacePermissionBridgeController(this, {
			create: UMB_LANGUAGE_PERMISSION_CREATE,
			update: UMB_LANGUAGE_PERMISSION_UPDATE,
		});

		this.routes.setRoutes([
			{
				path: 'create',
				component: UmbLanguageWorkspaceEditorElement,
				setup: async () => {
					await this.createScaffold({ parent: { entityType: UMB_LANGUAGE_ROOT_ENTITY_TYPE, unique: null } });

					new UmbWorkspaceIsNewRedirectController(
						this,
						this,
						this.getHostElement().shadowRoot!.querySelector('umb-router-slot')!,
					);
				},
			},
			{
				path: 'edit/:unique',
				component: UmbLanguageWorkspaceEditorElement,
				setup: (_component, info) => {
					this.removeUmbControllerByAlias(UmbWorkspaceIsNewRedirectControllerAlias);
					this.load(info.match.params.unique);
				},
			},
		]);
	}

	protected override _getNavigationParentItemPath(entity: UmbEntityModel | undefined): string | undefined {
		if (!entity?.unique) return UMB_LANGUAGE_ROOT_WORKSPACE_PATH;
		return UMB_EDIT_LANGUAGE_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
	}

	setCulture(unique: string) {
		this._data.updateCurrent({ unique });
	}

	setMandatory(isMandatory: boolean) {
		this._data.updateCurrent({ isMandatory });
	}

	setDefault(isDefault: boolean) {
		this._data.updateCurrent({ isDefault });
	}

	setFallbackCulture(unique: string) {
		this._data.updateCurrent({ fallbackIsoCode: unique });
	}
}

export { UmbLanguageWorkspaceContext as api };
