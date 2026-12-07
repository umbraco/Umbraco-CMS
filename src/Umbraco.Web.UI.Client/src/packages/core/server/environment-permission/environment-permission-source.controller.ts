import { UMB_SERVER_CONTEXT } from '../server.context-token.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import {
	UMB_GLOBAL_PERMISSION_TYPE,
	umbPermissionRegistry,
	type UmbPermission,
} from '@umbraco-cms/backoffice/permission';

const UMB_ENVIRONMENT_PERMISSION_SOURCE_KEY = 'Umb.EnvironmentPermission';

/**
 * Sets the permission verbs the server's environment denies as `'global'` denies in the permission registry. Created
 * by the core entry point for the lifetime of the backoffice.
 */
export class UmbEnvironmentPermissionSourceController extends UmbControllerBase {
	constructor(host: UmbControllerHost) {
		super(host);

		this.consumeContext(UMB_SERVER_CONTEXT, (context) => {
			this.observe(
				context?.serverInformation,
				(information) =>
					umbPermissionRegistry.setSource(
						UMB_ENVIRONMENT_PERMISSION_SOURCE_KEY,
						this.#createPermissions(information?.environmentPermissions.denied ?? []),
					),
				'_observeServerInformation',
			);
		});
	}

	/**
	 * Turns the denied verbs into a `'global'` deny. The server doesn't say why a verb is denied, so the reason is
	 * generic.
	 * @param {Array<string>} denied - The verbs the environment denies.
	 * @returns {Array<UmbPermission>} The deny, or none when nothing is denied.
	 */
	#createPermissions(denied: Array<string>): Array<UmbPermission> {
		if (denied.length === 0) return [];
		return [
			{
				type: UMB_GLOBAL_PERMISSION_TYPE,
				deny: denied,
				denyReason: {
					title: '#environmentPermissions_deniedTitle',
					detail: '#environmentPermissions_deniedDetail',
				},
			},
		];
	}

	override destroy() {
		super.destroy();
		umbPermissionRegistry.removeSource(UMB_ENVIRONMENT_PERMISSION_SOURCE_KEY);
	}
}
