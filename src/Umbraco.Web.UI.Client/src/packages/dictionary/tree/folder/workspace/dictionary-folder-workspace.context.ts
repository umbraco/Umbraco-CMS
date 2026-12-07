import { UMB_DICTIONARY_FOLDER_REPOSITORY_ALIAS, type UmbDictionaryFolderRepository } from '../repository/index.js';
import { UMB_DICTIONARY_FOLDER_ENTITY_TYPE } from '../entity.js';
import { UMB_DICTIONARY_FOLDER_WORKSPACE_ALIAS } from './constants.js';
import { UmbDictionaryFolderWorkspaceEditorElement } from './dictionary-folder-editor.element.js';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import {
	UmbEntityNamedDetailWorkspaceContextBase,
	type UmbRoutableWorkspaceContext,
	type UmbSubmittableWorkspaceContext,
} from '@umbraco-cms/backoffice/workspace';
import type { IRoutingInfo, PageComponent } from '@umbraco-cms/backoffice/router';
import type { UmbFolderModel } from '@umbraco-cms/backoffice/tree';

export class UmbDictionaryFolderWorkspaceContext
	extends UmbEntityNamedDetailWorkspaceContextBase<UmbFolderModel, UmbDictionaryFolderRepository>
	implements UmbSubmittableWorkspaceContext, UmbRoutableWorkspaceContext
{
	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: UMB_DICTIONARY_FOLDER_WORKSPACE_ALIAS,
			entityType: UMB_DICTIONARY_FOLDER_ENTITY_TYPE,
			detailRepositoryAlias: UMB_DICTIONARY_FOLDER_REPOSITORY_ALIAS,
		});

		this.routes.setRoutes([
			{
				path: 'edit/:unique',
				component: UmbDictionaryFolderWorkspaceEditorElement,
				setup: (component: PageComponent, info: IRoutingInfo) => {
					const unique = info.match.params.unique;
					this.load(unique);
				},
			},
		]);
	}
}

export { UmbDictionaryFolderWorkspaceContext as api };
