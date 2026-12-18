import { UMB_DOCUMENT_PERMISSION_PUBLISH, UMB_DOCUMENT_PERMISSION_UPDATE } from '../../../permissions/constants.js';
import { UMB_DOCUMENT_PUBLISHING_WORKSPACE_CONTEXT } from '../../workspace-context/constants.js';
import { UMB_DOCUMENT_WORKSPACE_CONTEXT } from '../../../constants.js';
import { UmbWorkspaceActionBase, type UmbWorkspaceActionArgs } from '@umbraco-cms/backoffice/workspace';
import { umbPermissionRegistry } from '@umbraco-cms/backoffice/permission';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

export class UmbDocumentSaveAndPublishWorkspaceAction extends UmbWorkspaceActionBase {
	constructor(host: UmbControllerHost, args: UmbWorkspaceActionArgs<never>) {
		super(host, args);

		// Opt in to isExecuting feedback so the workspace-action element waits
		// for the variant-picker modal (when present) before showing the spinner.
		this.setExecuting(false);

		this.disable();
		this.observe(
			umbPermissionRegistry.permissionDecision(this, {
				allOf: [UMB_DOCUMENT_PERMISSION_UPDATE, UMB_DOCUMENT_PERMISSION_PUBLISH],
			}),
			({ permitted }) => (permitted === true ? this.enable() : this.disable()),
			null,
		);
	}

	async hasAdditionalOptions() {
		const workspaceContext = await this.getContext(UMB_DOCUMENT_WORKSPACE_CONTEXT);
		if (!workspaceContext) {
			throw new Error('The workspace context is missing');
		}
		const variantOptions = await this.observe(workspaceContext.variantOptions).asPromise();
		const cultureVariantOptions = variantOptions?.filter((option) => option.segment === null);
		return cultureVariantOptions?.length > 1;
	}

	override async execute() {
		try {
			const workspaceContext = await this.getContext(UMB_DOCUMENT_PUBLISHING_WORKSPACE_CONTEXT);
			if (!workspaceContext) {
				throw new Error('The workspace context is missing');
			}
			await workspaceContext.saveAndPublish({
				onActionStarting: () => this.setExecuting(true),
			});
		} finally {
			this.setExecuting(false);
		}
	}
}

export { UmbDocumentSaveAndPublishWorkspaceAction as api };
