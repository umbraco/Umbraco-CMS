import { UmbContextProviderController } from '@umbraco-cms/backoffice/context-api';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UMB_CURRENT_USER_CONTEXT, type UmbCurrentUserModel } from '@umbraco-cms/backoffice/current-user';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbObjectState } from '@umbraco-cms/backoffice/observable-api';

/**
 * A host providing the current user, for user permission tests.
 */
@customElement('umb-test-current-user-fallback-permission-host')
export class UmbTestCurrentUserFallbackPermissionHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	#currentUser = new UmbObjectState<UmbCurrentUserModel | undefined>(undefined);

	constructor() {
		super();
		new UmbContextProviderController(this, UMB_CURRENT_USER_CONTEXT, {
			currentUser: this.#currentUser.asObservable(),
			getHostElement: () => this,
		} as unknown as typeof UMB_CURRENT_USER_CONTEXT.TYPE);
	}

	setFallbackPermissions(fallbackPermissions: Array<string>) {
		this.#currentUser.setValue({ fallbackPermissions } as UmbCurrentUserModel);
	}
}
