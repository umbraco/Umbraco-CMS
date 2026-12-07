import { UMB_DOCUMENT_PERMISSION_TYPE, UMB_DOCUMENT_PERMISSIONS } from '../constants.js';
import type { UmbDocumentPermissionMeta } from '../types.js';
import { isDocumentUserPermission } from '../../user-permissions/document/utils.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UMB_CURRENT_USER_CONTEXT, type UmbCurrentUserModel } from '@umbraco-cms/backoffice/current-user';
import { umbPermissionRegistry, type UmbPermission } from '@umbraco-cms/backoffice/permission';

export const UMB_CURRENT_USER_DOCUMENT_PERMISSION_SOURCE_KEY = 'Umb.CurrentUserPermission.Document';

/**
 * Sets the document permissions the current user's groups grant in the permission registry: the default permissions,
 * and a permission per document that has its own. Created by the documents entry point for the lifetime of the
 * backoffice.
 */
export class UmbCurrentUserDocumentPermissionSourceController extends UmbControllerBase {
	constructor(host: UmbControllerHost) {
		super(host);

		this.consumeContext(UMB_CURRENT_USER_CONTEXT, (context) => {
			this.observe(
				context?.currentUser,
				(user) =>
					umbPermissionRegistry.setSource(
						UMB_CURRENT_USER_DOCUMENT_PERMISSION_SOURCE_KEY,
						user ? this.#createPermissions(user) : [],
					),
				'_observeCurrentUser',
			);
		});
	}

	/**
	 * Turns the current user's document permissions into permissions of the document permission type.
	 * @param {UmbCurrentUserModel} user - The current user.
	 * @returns {Array<UmbPermission<UmbDocumentPermissionMeta>>} The default permission, then one per document.
	 */
	#createPermissions(user: UmbCurrentUserModel): Array<UmbPermission<UmbDocumentPermissionMeta>> {
		const defaults: UmbPermission<UmbDocumentPermissionMeta> = {
			type: UMB_DOCUMENT_PERMISSION_TYPE,
			allow: this.#filterDocumentVerbs(user.fallbackPermissions),
		};
		const perDocument = user.permissions.filter(isDocumentUserPermission).map(
			(permission): UmbPermission<UmbDocumentPermissionMeta> => ({
				type: UMB_DOCUMENT_PERMISSION_TYPE,
				meta: { document: { unique: permission.document.id } },
				allow: this.#filterDocumentVerbs(permission.verbs),
			}),
		);
		return [defaults, ...perDocument];
	}

	/**
	 * Keeps only the document permission verbs.
	 * @param {Array<string>} verbs - The verbs to filter.
	 * @returns {Array<string>} The document permission verbs among them.
	 */
	#filterDocumentVerbs(verbs: Array<string>) {
		return verbs.filter((verb) => UMB_DOCUMENT_PERMISSIONS.includes(verb));
	}

	override destroy() {
		super.destroy();
		umbPermissionRegistry.removeSource(UMB_CURRENT_USER_DOCUMENT_PERMISSION_SOURCE_KEY);
	}
}
