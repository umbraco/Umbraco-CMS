import { UMB_ELEMENT_FOLDER_PERMISSION_TYPE, UMB_ELEMENT_PERMISSION_TYPE } from '../constants.js';
import type { UmbElementFolderPermissionMeta, UmbElementPermissionMeta } from '../types.js';
import { UMB_ELEMENT_ENTITY_TYPE, UMB_ELEMENT_FOLDER_ENTITY_TYPE } from '../../entity.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UMB_CURRENT_USER_CONTEXT, type UmbCurrentUserModel } from '@umbraco-cms/backoffice/current-user';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { umbPermissionRegistry, type UmbPermission } from '@umbraco-cms/backoffice/permission';

const UMB_CURRENT_USER_ELEMENT_PERMISSION_SOURCE_KEY = 'Umb.CurrentUserPermission.Element';

interface UmbElementUserPermissionModel {
	$type: 'ElementPermissionPresentationModel';
	element: { id: string };
	verbs: Array<string>;
}

interface UmbElementFolderUserPermissionModel {
	$type: 'ElementContainerPermissionPresentationModel';
	elementContainer: { id: string };
	verbs: Array<string>;
}

const isElementUserPermission = (permission: unknown): permission is UmbElementUserPermissionModel =>
	(permission as UmbElementUserPermissionModel).$type === 'ElementPermissionPresentationModel';

const isElementFolderUserPermission = (permission: unknown): permission is UmbElementFolderUserPermissionModel =>
	(permission as UmbElementFolderUserPermissionModel).$type === 'ElementContainerPermissionPresentationModel';

/**
 * Sets the element and element folder permissions the current user's groups grant in the permission registry: the
 * default permissions, and a permission per element or element folder that has its own. A verb counts as an element
 * (or element folder) verb when an `entityUserPermission` registers it for elements (or element folders); the user's
 * other default verbs apply everywhere through the user management source.
 * Created by the elements entry point for the lifetime of the backoffice.
 */
export class UmbCurrentUserElementPermissionSourceController extends UmbControllerBase {
	#user?: UmbCurrentUserModel;
	#elementVerbs: Array<string> = [];
	#elementFolderVerbs: Array<string> = [];

	constructor(host: UmbControllerHost) {
		super(host);

		this.observe(
			umbExtensionsRegistry.byTypeAndFilter(
				'entityUserPermission',
				(manifest) =>
					manifest.forEntityTypes.includes(UMB_ELEMENT_ENTITY_TYPE) ||
					manifest.forEntityTypes.includes(UMB_ELEMENT_FOLDER_ENTITY_TYPE),
			),
			(manifests) => {
				this.#elementVerbs = manifests
					.filter((manifest) => manifest.forEntityTypes.includes(UMB_ELEMENT_ENTITY_TYPE))
					.flatMap((manifest) => manifest.meta.verbs);
				this.#elementFolderVerbs = manifests
					.filter((manifest) => manifest.forEntityTypes.includes(UMB_ELEMENT_FOLDER_ENTITY_TYPE))
					.flatMap((manifest) => manifest.meta.verbs);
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
			UMB_CURRENT_USER_ELEMENT_PERMISSION_SOURCE_KEY,
			this.#user
				? [...this.#createElementPermissions(this.#user), ...this.#createElementFolderPermissions(this.#user)]
				: [],
		);
	}

	/**
	 * Turns the current user's element permissions into permissions of the element permission type.
	 * @param {UmbCurrentUserModel} user - The current user.
	 * @returns {Array<UmbPermission<UmbElementPermissionMeta>>} The default permission, then one per element.
	 */
	#createElementPermissions(user: UmbCurrentUserModel): Array<UmbPermission<UmbElementPermissionMeta>> {
		const defaults: UmbPermission<UmbElementPermissionMeta> = {
			type: UMB_ELEMENT_PERMISSION_TYPE,
			allow: this.#filter(user.fallbackPermissions, this.#elementVerbs),
		};
		const perElement = user.permissions.filter(isElementUserPermission).map(
			(permission): UmbPermission<UmbElementPermissionMeta> => ({
				type: UMB_ELEMENT_PERMISSION_TYPE,
				meta: { element: { unique: permission.element.id } },
				allow: this.#filter(permission.verbs, this.#elementVerbs),
			}),
		);
		return [defaults, ...perElement];
	}

	/**
	 * Turns the current user's element folder permissions into permissions of the element folder permission type.
	 * @param {UmbCurrentUserModel} user - The current user.
	 * @returns {Array<UmbPermission<UmbElementFolderPermissionMeta>>} The default permission, then one per folder.
	 */
	#createElementFolderPermissions(user: UmbCurrentUserModel): Array<UmbPermission<UmbElementFolderPermissionMeta>> {
		const defaults: UmbPermission<UmbElementFolderPermissionMeta> = {
			type: UMB_ELEMENT_FOLDER_PERMISSION_TYPE,
			allow: this.#filter(user.fallbackPermissions, this.#elementFolderVerbs),
		};
		const perFolder = user.permissions.filter(isElementFolderUserPermission).map(
			(permission): UmbPermission<UmbElementFolderPermissionMeta> => ({
				type: UMB_ELEMENT_FOLDER_PERMISSION_TYPE,
				meta: { elementFolder: { unique: permission.elementContainer.id } },
				allow: this.#filter(permission.verbs, this.#elementFolderVerbs),
			}),
		);
		return [defaults, ...perFolder];
	}

	#filter(verbs: Array<string>, known: Array<string>) {
		return verbs.filter((verb) => known.includes(verb));
	}

	override destroy() {
		super.destroy();
		umbPermissionRegistry.removeSource(UMB_CURRENT_USER_ELEMENT_PERMISSION_SOURCE_KEY);
	}
}
