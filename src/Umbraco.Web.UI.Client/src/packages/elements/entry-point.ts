import { UmbManagementApiElementFolderItemDataCacheInvalidationManager } from './folder/repository/item/element-folder-item.server.cache-invalidation.manager.js';
import { UmbCurrentUserElementPermissionSourceController } from './permissions/current-user/current-user-element-permission-source.controller.js';
import type { UmbEntryPointOnInit, UmbEntryPointOnUnload } from '@umbraco-cms/backoffice/extension-api';

import './global-components/index.js';

let folderItemDataCacheInvalidationManager: UmbManagementApiElementFolderItemDataCacheInvalidationManager | undefined;
let currentUserElementPermissionSource: UmbCurrentUserElementPermissionSourceController | undefined;

export const onInit: UmbEntryPointOnInit = (host) => {
	folderItemDataCacheInvalidationManager = new UmbManagementApiElementFolderItemDataCacheInvalidationManager(host);
	currentUserElementPermissionSource = new UmbCurrentUserElementPermissionSourceController(host);
};

export const onUnload: UmbEntryPointOnUnload = () => {
	folderItemDataCacheInvalidationManager?.destroy();
	currentUserElementPermissionSource?.destroy();
};
