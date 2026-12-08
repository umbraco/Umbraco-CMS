import { UmbCurrentUserFallbackPermissionSourceController } from './user-permission/current-user/current-user-fallback-permission-source.controller.js';
import type { UmbEntryPointOnInit, UmbEntryPointOnUnload } from '@umbraco-cms/backoffice/extension-api';

let currentUserFallbackPermissionSource: UmbCurrentUserFallbackPermissionSourceController | undefined;

export const onInit: UmbEntryPointOnInit = (host) => {
	currentUserFallbackPermissionSource = new UmbCurrentUserFallbackPermissionSourceController(host);
};

export const onUnload: UmbEntryPointOnUnload = () => {
	currentUserFallbackPermissionSource?.destroy();
};
