import { UmbCurrentUserDefaultPermissionSourceController } from './user-permission/current-user/current-user-default-permission-source.controller.js';
import type { UmbEntryPointOnInit, UmbEntryPointOnUnload } from '@umbraco-cms/backoffice/extension-api';

let currentUserDefaultPermissionSource: UmbCurrentUserDefaultPermissionSourceController | undefined;

export const onInit: UmbEntryPointOnInit = (host) => {
	currentUserDefaultPermissionSource = new UmbCurrentUserDefaultPermissionSourceController(host);
};

export const onUnload: UmbEntryPointOnUnload = () => {
	currentUserDefaultPermissionSource?.destroy();
};
