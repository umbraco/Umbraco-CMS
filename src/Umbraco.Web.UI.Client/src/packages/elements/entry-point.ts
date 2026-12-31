import { UmbCurrentUserElementPermissionSourceController } from './permissions/current-user/current-user-element-permission-source.controller.js';
import type { UmbEntryPointOnInit, UmbEntryPointOnUnload } from '@umbraco-cms/backoffice/extension-api';

let currentUserElementPermissionSource: UmbCurrentUserElementPermissionSourceController | undefined;

export const onInit: UmbEntryPointOnInit = (host) => {
	currentUserElementPermissionSource = new UmbCurrentUserElementPermissionSourceController(host);
};

export const onUnload: UmbEntryPointOnUnload = () => {
	currentUserElementPermissionSource?.destroy();
};
