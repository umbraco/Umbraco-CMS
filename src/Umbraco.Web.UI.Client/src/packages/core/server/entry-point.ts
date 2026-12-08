import { UmbEnvironmentPermissionSourceController } from './environment-permission/environment-permission-source.controller.js';
import type { UmbEntryPointOnInit, UmbEntryPointOnUnload } from '@umbraco-cms/backoffice/extension-api';

let environmentPermissionSource: UmbEnvironmentPermissionSourceController | undefined;

export const onInit: UmbEntryPointOnInit = (host) => {
	environmentPermissionSource = new UmbEnvironmentPermissionSourceController(host);
};

export const onUnload: UmbEntryPointOnUnload = () => {
	environmentPermissionSource?.destroy();
};
