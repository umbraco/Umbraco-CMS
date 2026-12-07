import { UMB_DICTIONARY_FOLDER_ENTITY_TYPE } from '../entity.js';
import type { UmbDictionaryFolderWorkspaceContext } from './dictionary-folder-workspace.context.js';
import { UmbContextToken } from '@umbraco-cms/backoffice/context-api';
import type { UmbWorkspaceContext } from '@umbraco-cms/backoffice/workspace';

export const UMB_DICTIONARY_FOLDER_WORKSPACE_CONTEXT = new UmbContextToken<
	UmbWorkspaceContext,
	UmbDictionaryFolderWorkspaceContext
>(
	'UmbWorkspaceContext',
	undefined,
	(context): context is UmbDictionaryFolderWorkspaceContext =>
		context.getEntityType?.() === UMB_DICTIONARY_FOLDER_ENTITY_TYPE,
);
