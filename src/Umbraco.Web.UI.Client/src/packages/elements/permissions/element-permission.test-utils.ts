import { manifests as elementUserPermissionManifests } from '../user-permissions/manifests.js';
import { manifests as elementFolderUserPermissionManifests } from '../folder/user-permissions/manifests.js';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbContextProviderController } from '@umbraco-cms/backoffice/context-api';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UMB_CURRENT_USER_CONTEXT, type UmbCurrentUserModel } from '@umbraco-cms/backoffice/current-user';
import { UmbAncestorsEntityContext, UmbEntityContext } from '@umbraco-cms/backoffice/entity';
import { UmbObjectState } from '@umbraco-cms/backoffice/observable-api';

/** The user permissions registered for elements and element folders, which decide the current user's verbs for them. */
export const ELEMENT_ENTITY_USER_PERMISSION_MANIFESTS = [
	...elementUserPermissionManifests,
	...elementFolderUserPermissionManifests,
].filter((manifest) => manifest.type === 'entityUserPermission') as Array<UmbExtensionManifest>;

export interface UmbTestElementPermissionUser {
	fallbackPermissions?: Array<string>;
	elementPermissions?: Array<{ unique: string; verbs: Array<string> }>;
	elementFolderPermissions?: Array<{ unique: string; verbs: Array<string> }>;
}

/**
 * A host providing the current user, and optionally an entity and its ancestors, for element permission tests.
 */
@customElement('umb-test-element-permission-host')
export class UmbTestElementPermissionHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	#currentUser = new UmbObjectState<UmbCurrentUserModel | undefined>(undefined);
	#entityContext?: UmbEntityContext;
	#ancestorsContext?: UmbAncestorsEntityContext;

	constructor() {
		super();
		new UmbContextProviderController(this, UMB_CURRENT_USER_CONTEXT, {
			currentUser: this.#currentUser.asObservable(),
			getHostElement: () => this,
		} as unknown as typeof UMB_CURRENT_USER_CONTEXT.TYPE);
	}

	withEntityContext() {
		this.#entityContext = new UmbEntityContext(this);
		this.#ancestorsContext = new UmbAncestorsEntityContext(this);
		return this;
	}

	setUser(user: UmbTestElementPermissionUser) {
		this.#currentUser.setValue({
			fallbackPermissions: user.fallbackPermissions ?? [],
			permissions: [
				...(user.elementPermissions ?? []).map(({ unique, verbs }) => ({
					$type: 'ElementPermissionPresentationModel',
					element: { id: unique },
					verbs,
				})),
				...(user.elementFolderPermissions ?? []).map(({ unique, verbs }) => ({
					$type: 'ElementContainerPermissionPresentationModel',
					elementContainer: { id: unique },
					verbs,
				})),
			],
		} as unknown as UmbCurrentUserModel);
	}

	setEntity(entityType: string, unique: string | null, ancestorUniques: Array<string> = []) {
		this.#ancestorsContext!.setAncestors(
			ancestorUniques.map((ancestorUnique) => ({ unique: ancestorUnique, entityType: 'element-folder' })),
		);
		this.#entityContext!.setUnique(unique);
		this.#entityContext!.setEntityType(entityType);
	}
}
