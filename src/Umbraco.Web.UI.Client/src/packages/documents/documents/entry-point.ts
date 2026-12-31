import { UmbManagementApiDocumentItemDataCacheInvalidationManager } from './item/repository/document-item.server.cache-invalidation.manager.js';
import { UmbCurrentUserDocumentPermissionSourceController } from './permissions/current-user/current-user-document-permission-source.controller.js';
import type { UmbEntryPointOnInit, UmbEntryPointOnUnload } from '@umbraco-cms/backoffice/extension-api';

let itemDataCacheInvalidationManager: UmbManagementApiDocumentItemDataCacheInvalidationManager | undefined;
let currentUserDocumentPermissionSource: UmbCurrentUserDocumentPermissionSourceController | undefined;

export const onInit: UmbEntryPointOnInit = (host) => {
	itemDataCacheInvalidationManager = new UmbManagementApiDocumentItemDataCacheInvalidationManager(host);
	currentUserDocumentPermissionSource = new UmbCurrentUserDocumentPermissionSourceController(host);
};

export const onUnload: UmbEntryPointOnUnload = () => {
	itemDataCacheInvalidationManager?.destroy();
	currentUserDocumentPermissionSource?.destroy();
};
