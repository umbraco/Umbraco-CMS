import { UMB_DOCUMENT_ENTITY_TYPE } from '../entity.js';
import { manifests as documentUserPermissionManifests } from '../user-permissions/document/manifests.js';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbContextProviderController } from '@umbraco-cms/backoffice/context-api';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UMB_CURRENT_USER_CONTEXT, type UmbCurrentUserModel } from '@umbraco-cms/backoffice/current-user';
import { UmbAncestorsEntityContext, UmbEntityContext } from '@umbraco-cms/backoffice/entity';
import { UmbObjectState } from '@umbraco-cms/backoffice/observable-api';

/** The user permissions registered for documents, which decide the document verbs of the current user. */
export const DOCUMENT_ENTITY_USER_PERMISSION_MANIFESTS = documentUserPermissionManifests.filter(
	(manifest) => manifest.type === 'entityUserPermission',
) as Array<UmbExtensionManifest>;

export interface UmbTestDocumentPermissionUser {
	fallbackPermissions?: Array<string>;
	documentPermissions?: Array<{ unique: string; verbs: Array<string> }>;
	otherPermissions?: Array<unknown>;
	hasDocumentRootAccess?: boolean;
	documentStartNodeUniques?: Array<string>;
}

/**
 * A host providing the current user, and optionally an entity and its ancestors, for document permission tests.
 */
@customElement('umb-test-document-permission-host')
export class UmbTestDocumentPermissionHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	#currentUser = new UmbObjectState<UmbCurrentUserModel | undefined>(undefined);
	#entityContext?: UmbEntityContext;
	#ancestorsContext?: UmbAncestorsEntityContext;

	constructor() {
		super();
		new UmbContextProviderController(this, UMB_CURRENT_USER_CONTEXT, {
			currentUser: this.#currentUser.asObservable(),
			hasDocumentRootAccess: this.#currentUser.asObservablePart((user) => user?.hasDocumentRootAccess),
			documentStartNodeUniques: this.#currentUser.asObservablePart((user) => user?.documentStartNodeUniques),
			getHostElement: () => this,
		} as unknown as typeof UMB_CURRENT_USER_CONTEXT.TYPE);
	}

	withEntityContext() {
		this.#entityContext = new UmbEntityContext(this);
		this.#ancestorsContext = new UmbAncestorsEntityContext(this);
		return this;
	}

	setUser(user: UmbTestDocumentPermissionUser) {
		this.#currentUser.setValue({
			fallbackPermissions: user.fallbackPermissions ?? [],
			permissions: [
				...(user.documentPermissions ?? []).map(({ unique, verbs }) => ({
					$type: 'DocumentPermissionPresentationModel',
					document: { id: unique },
					verbs,
				})),
				...(user.otherPermissions ?? []),
			],
			hasDocumentRootAccess: user.hasDocumentRootAccess ?? true,
			documentStartNodeUniques: (user.documentStartNodeUniques ?? []).map((unique) => ({ unique })),
		} as UmbCurrentUserModel);
	}

	setEntity(entityType: string, unique: string | null) {
		this.#entityContext!.setUnique(unique);
		this.#entityContext!.setEntityType(entityType);
	}

	setDocument(unique: string, ancestorUniques: Array<string> = []) {
		this.#ancestorsContext!.setAncestors(
			ancestorUniques.map((ancestorUnique) => ({ unique: ancestorUnique, entityType: UMB_DOCUMENT_ENTITY_TYPE })),
		);
		this.setEntity(UMB_DOCUMENT_ENTITY_TYPE, unique);
	}
}
