import type { UmbWebhookDetailRepository } from '../repository/index.js';
import { UMB_WEBHOOK_DETAIL_REPOSITORY_ALIAS } from '../repository/index.js';
import { UMB_WEBHOOK_ENTITY_TYPE, UMB_WEBHOOK_ROOT_ENTITY_TYPE, UMB_WEBHOOK_WORKSPACE_ALIAS } from '../../entity.js';
import { UMB_EDIT_WEBHOOK_WORKSPACE_PATH_PATTERN } from '../paths.js';
import { UMB_WEBHOOK_ROOT_WORKSPACE_PATH } from '../../webhook-root/paths.js';
import type { UmbWebhookDetailModel } from '../types.js';
import type { UmbWebhookEventModel } from '../../webhook-event/types.js';
import { UMB_WEBHOOK_PERMISSION_CREATE, UMB_WEBHOOK_PERMISSION_UPDATE } from '../permissions/constants.js';
import { UmbWebhookWorkspaceEditorElement } from './webhook-workspace-editor.element.js';
import {
	UmbEntityNamedDetailWorkspaceContextBase,
	UmbWorkspaceIsNewRedirectController,
	UmbWorkspaceIsNewRedirectControllerAlias,
	UmbEntityDetailWorkspacePermissionBridgeController,
} from '@umbraco-cms/backoffice/workspace';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbSubmittableWorkspaceContext, UmbRoutableWorkspaceContext } from '@umbraco-cms/backoffice/workspace';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';

export class UmbWebhookWorkspaceContext
	extends UmbEntityNamedDetailWorkspaceContextBase<UmbWebhookDetailModel, UmbWebhookDetailRepository>
	implements UmbSubmittableWorkspaceContext, UmbRoutableWorkspaceContext
{
	// Observable states
	readonly headers = this._data.createObservablePartOfCurrent((data) => data?.headers);
	readonly enabled = this._data.createObservablePartOfCurrent((data) => data?.enabled);
	readonly url = this._data.createObservablePartOfCurrent((data) => data?.url);
	readonly description = this._data.createObservablePartOfCurrent((data) => data?.description);
	readonly events = this._data.createObservablePartOfCurrent((data) => data?.events);
	readonly contentTypes = this._data.createObservablePartOfCurrent((data) => data?.contentTypes);

	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: UMB_WEBHOOK_WORKSPACE_ALIAS,
			entityType: UMB_WEBHOOK_ENTITY_TYPE,
			detailRepositoryAlias: UMB_WEBHOOK_DETAIL_REPOSITORY_ALIAS,
		});

		new UmbEntityDetailWorkspacePermissionBridgeController(this, {
			create: UMB_WEBHOOK_PERMISSION_CREATE,
			update: UMB_WEBHOOK_PERMISSION_UPDATE,
		});

		this.routes.setRoutes([
			{
				path: 'create',
				component: UmbWebhookWorkspaceEditorElement,
				setup: async () => {
					await this.createScaffold({ parent: { entityType: UMB_WEBHOOK_ROOT_ENTITY_TYPE, unique: null } });

					new UmbWorkspaceIsNewRedirectController(
						this,
						this,
						this.getHostElement().shadowRoot!.querySelector('umb-router-slot')!,
					);
				},
			},
			{
				path: 'edit/:unique',
				component: UmbWebhookWorkspaceEditorElement,
				setup: (_component, info) => {
					this.removeUmbControllerByAlias(UmbWorkspaceIsNewRedirectControllerAlias);
					this.load(info.match.params.unique);
				},
			},
		]);
	}

	protected override _getNavigationParentItemPath(entity: UmbEntityModel | undefined): string | undefined {
		if (!entity?.unique) return UMB_WEBHOOK_ROOT_WORKSPACE_PATH;
		return UMB_EDIT_WEBHOOK_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
	}

	/**
	 * Sets the events
	 * @param {Array<UmbWebhookEventModel>} events - The events
	 * @memberof UmbWebhookWorkspaceContext
	 */
	setEvents(events: Array<UmbWebhookEventModel>) {
		this._data.updateCurrent({ events });
	}

	/**
	 * Gets the events
	 * @returns {Array<UmbWebhookEventModel>} The events
	 * @memberof UmbWebhookWorkspaceContext
	 */
	getEvents(): Array<UmbWebhookEventModel> | undefined {
		return this._data.getCurrent()?.events;
	}

	/**
	 * Sets the headers
	 * @param {{ [key: string]: string }} headers - The headers
	 * @memberof UmbWebhookWorkspaceContext
	 */
	setHeaders(headers: { [key: string]: string }) {
		this._data.updateCurrent({ headers });
	}

	/**
	 * Gets the headers
	 * @returns {UmbWebhookDetailModel['headers']} - The headers
	 * @memberof UmbWebhookWorkspaceContext
	 */
	getHeaders(): UmbWebhookDetailModel['headers'] | undefined {
		return this._data.getCurrent()?.headers;
	}

	/**
	 * Sets the content types
	 * @param {string[]} types - The content types
	 * @memberof UmbWebhookWorkspaceContext
	 */
	setTypes(types: string[]) {
		this._data.updateCurrent({ contentTypes: types });
	}

	/**
	 * Gets the content types
	 * @returns {string[]} - The content types
	 * @memberof UmbWebhookWorkspaceContext
	 */
	getTypes(): string[] | undefined {
		return this._data.getCurrent()?.contentTypes;
	}

	/**
	 * Sets the URL
	 * @param {string} url - The URL
	 * @memberof UmbWebhookWorkspaceContext
	 */
	setUrl(url: string) {
		this._data.updateCurrent({ url });
	}

	/**
	 * Sets the description
	 * @param {string} description - The description
	 * @memberof UmbWebhookWorkspaceContext
	 */
	setDescription(description: string) {
		this._data.updateCurrent({ description });
	}

	/**
	 * Gets the URL
	 * @returns {string} - The URL
	 * @memberof UmbWebhookWorkspaceContext
	 */
	getUrl(): string | undefined {
		return this._data.getCurrent()?.url;
	}

	/**
	 * Sets the enabled state
	 * @param {boolean} enabled - The enabled state
	 * @memberof UmbWebhookWorkspaceContext
	 */
	setEnabled(enabled: boolean) {
		this._data.updateCurrent({ enabled });
	}

	/**
	 * Gets the enabled state
	 * @returns {boolean} - The enabled state
	 * @memberof UmbWebhookWorkspaceContext
	 */
	getEnabled(): boolean | undefined {
		return this._data.getCurrent()?.enabled;
	}
}

export { UmbWebhookWorkspaceContext as api };
