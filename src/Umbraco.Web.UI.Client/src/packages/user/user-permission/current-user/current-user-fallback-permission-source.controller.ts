import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UMB_CURRENT_USER_CONTEXT } from '@umbraco-cms/backoffice/current-user';
import { UMB_GLOBAL_PERMISSION_TYPE, umbPermissionRegistry } from '@umbraco-cms/backoffice/permission';

const UMB_CURRENT_USER_FALLBACK_PERMISSION_SOURCE_KEY = 'Umb.CurrentUserPermission.Fallback';

/**
 * Allows the current user's default permissions everywhere in the permission registry. Permission types that refine
 * them for their own entities, such as documents, deny what they restrict. Created by the user management entry point
 * for the lifetime of the backoffice.
 */
export class UmbCurrentUserFallbackPermissionSourceController extends UmbControllerBase {
	constructor(host: UmbControllerHost) {
		super(host);

		this.consumeContext(UMB_CURRENT_USER_CONTEXT, (context) => {
			this.observe(
				context?.currentUser,
				(user) =>
					umbPermissionRegistry.setSource(
						UMB_CURRENT_USER_FALLBACK_PERMISSION_SOURCE_KEY,
						user ? [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: user.fallbackPermissions }] : [],
					),
				'_observeCurrentUser',
			);
		});
	}

	override destroy() {
		super.destroy();
		umbPermissionRegistry.removeSource(UMB_CURRENT_USER_FALLBACK_PERMISSION_SOURCE_KEY);
	}
}
