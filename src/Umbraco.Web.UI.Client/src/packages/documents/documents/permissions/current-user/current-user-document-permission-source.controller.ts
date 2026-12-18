import { UMB_DOCUMENT_PERMISSION_TYPE } from '../constants.js';
import type { UmbDocumentPermissionMeta } from '../types.js';
import { UMB_DOCUMENT_ENTITY_TYPE } from '../../entity.js';
import { isDocumentUserPermission } from '../../user-permissions/document/utils.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UMB_CURRENT_USER_CONTEXT, type UmbCurrentUserModel } from '@umbraco-cms/backoffice/current-user';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { umbPermissionRegistry, type UmbPermission } from '@umbraco-cms/backoffice/permission';

const UMB_CURRENT_USER_DOCUMENT_PERMISSION_SOURCE_KEY = 'Umb.CurrentUserPermission.Document';

/**
 * Sets the document permissions the current user's groups grant in the permission registry: the default permissions,
 * and a permission per document that has its own. A verb counts as a document verb when an `entityUserPermission`
 * registers it for documents; the user's other default verbs apply everywhere through the user management source.
 * Created by the documents entry point for the lifetime of the backoffice.
 */
export class UmbCurrentUserDocumentPermissionSourceController extends UmbControllerBase {
	#user?: UmbCurrentUserModel;
	#documentVerbs: Array<string> = [];

	constructor(host: UmbControllerHost) {
		super(host);

		this.observe(
			umbExtensionsRegistry.byTypeAndFilter('entityUserPermission', (manifest) =>
				manifest.forEntityTypes.includes(UMB_DOCUMENT_ENTITY_TYPE),
			),
			(manifests) => {
				this.#documentVerbs = manifests.flatMap((manifest) => manifest.meta.verbs);
				this.#setPermissions();
			},
			null,
		);

		this.consumeContext(UMB_CURRENT_USER_CONTEXT, (context) => {
			this.observe(
				context?.currentUser,
				(user) => {
					this.#user = user;
					this.#setPermissions();
				},
				'_observeCurrentUser',
			);
		});
	}

	#setPermissions() {
		umbPermissionRegistry.setSource(
			UMB_CURRENT_USER_DOCUMENT_PERMISSION_SOURCE_KEY,
			this.#user ? this.#createPermissions(this.#user) : [],
		);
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
	 * Keeps only the document verbs: the verbs that an `entityUserPermission` registers for documents.
	 * @param {Array<string>} verbs - The verbs to filter.
	 * @returns {Array<string>} The document permission verbs among them.
	 */
	#filterDocumentVerbs(verbs: Array<string>) {
		return verbs.filter((verb) => this.#documentVerbs.includes(verb));
	}

	override destroy() {
		super.destroy();
		umbPermissionRegistry.removeSource(UMB_CURRENT_USER_DOCUMENT_PERMISSION_SOURCE_KEY);
	}
}
