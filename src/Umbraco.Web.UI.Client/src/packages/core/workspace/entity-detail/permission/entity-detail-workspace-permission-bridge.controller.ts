import { UMB_ENTITY_DETAIL_WORKSPACE_CONTEXT } from '../entity-detail-workspace.context-token.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { umbPermissionRegistry, type UmbPermissionDecision } from '@umbraco-cms/backoffice/permission';

const PERMISSION_UNIQUE = 'umbEntityDetailWorkspacePermission';

export interface UmbEntityDetailWorkspacePermissionBridgeControllerArgs {
	/** The permission verb required to create the entity, such as `Umb.DocumentType.Create`. */
	create?: string;
	/** The permission verb required to update the entity, such as `Umb.DocumentType.Update`. */
	update?: string;
}

/**
 * Applies the permission registry's decisions to the entity-detail workspace: a read-only rule while saving is denied
 * (the create verb for a new entity, the update verb for an existing one), and the forbidden state while creating is
 * denied. While a decision is undetermined, the last determined one keeps applying. Read the workspace's `readOnlyGuard` and `forbidden` state,
 * not this controller.
 */
export class UmbEntityDetailWorkspacePermissionBridgeController extends UmbControllerBase {
	#workspaceContext?: typeof UMB_ENTITY_DETAIL_WORKSPACE_CONTEXT.TYPE;
	#isNew?: boolean;
	#createDecision?: UmbPermissionDecision;
	#updateDecision?: UmbPermissionDecision;

	constructor(host: UmbControllerHost, args: UmbEntityDetailWorkspacePermissionBridgeControllerArgs) {
		super(host);

		if (args.create) {
			this.observe(
				umbPermissionRegistry.permissionDecision(this, { allOf: [args.create] }),
				(decision) => {
					if (decision.permitted === undefined) return;
					this.#createDecision = decision;
					this.#update();
				},
				null,
			);
		}

		if (args.update) {
			this.observe(
				umbPermissionRegistry.permissionDecision(this, { allOf: [args.update] }),
				(decision) => {
					if (decision.permitted === undefined) return;
					this.#updateDecision = decision;
					this.#update();
				},
				null,
			);
		}

		this.consumeContext(UMB_ENTITY_DETAIL_WORKSPACE_CONTEXT, (context) => {
			this.#clear();
			this.#workspaceContext = context;
			this.#isNew = undefined;
			this.observe(
				context?.isNew,
				(isNew) => {
					this.#isNew = isNew;
					this.#update();
				},
				'_observeIsNew',
			);
		});
	}

	#update() {
		const context = this.#workspaceContext;
		if (!context) return;

		const saveDecision =
			this.#isNew === undefined ? undefined : this.#isNew ? this.#createDecision : this.#updateDecision;
		if (saveDecision?.permitted === false) {
			context.readOnlyGuard.addRule({
				unique: PERMISSION_UNIQUE,
				permitted: true,
				message: saveDecision.denyReasons[0]?.title,
			});
		} else {
			context.readOnlyGuard.removeRule(PERMISSION_UNIQUE);
		}

		const existingState = context.forbidden.getStates().find((state) => state.unique === PERMISSION_UNIQUE);
		if (this.#isNew === true && this.#createDecision?.permitted === false) {
			const reason = this.#createDecision.denyReasons[0];
			if (existingState) {
				if (existingState.reason?.title === reason?.title && existingState.reason?.detail === reason?.detail) return;
				context.forbidden.removeState(PERMISSION_UNIQUE);
			}
			context.forbidden.addState({ unique: PERMISSION_UNIQUE, reason });
		} else if (existingState) {
			context.forbidden.removeState(PERMISSION_UNIQUE);
		}
	}

	#clear() {
		this.#workspaceContext?.readOnlyGuard.removeRule(PERMISSION_UNIQUE);
		this.#workspaceContext?.forbidden.removeState(PERMISSION_UNIQUE);
	}
}
