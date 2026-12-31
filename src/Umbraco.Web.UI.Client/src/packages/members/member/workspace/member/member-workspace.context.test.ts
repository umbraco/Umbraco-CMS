import { UMB_MEMBER_ROOT_ENTITY_TYPE } from '../../entity.js';
import { UMB_MEMBER_ROOT_WORKSPACE_PATH } from '../../paths.js';
import { UmbMemberWorkspaceContext } from './member-workspace.context.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UmbParentEntityContext } from '@umbraco-cms/backoffice/entity';
import { customElement } from '@umbraco-cms/backoffice/external/lit';

@customElement('umb-test-member-workspace-context-host')
class UmbTestMemberWorkspaceContextHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbMemberWorkspaceContext', () => {
	let host: UmbTestMemberWorkspaceContextHostElement;
	let parentContext: UmbParentEntityContext;
	let context: UmbMemberWorkspaceContext;

	beforeEach(async () => {
		host = new UmbTestMemberWorkspaceContextHostElement();
		document.body.appendChild(host);

		parentContext = new UmbParentEntityContext(host);
		context = new UmbMemberWorkspaceContext(host);
		await aTimeout(0);
	});

	afterEach(() => {
		document.body.removeChild(host);
	});

	it('navigates to the member root once its entity is gone, so a deleted member is not left open', async () => {
		parentContext.setParent({ entityType: UMB_MEMBER_ROOT_ENTITY_TYPE, unique: null });
		await aTimeout(0);

		let path: string | undefined;
		context.observe(context.navigationParentItemPath, (value) => (path = value), null);

		expect(path).to.equal(UMB_MEMBER_ROOT_WORKSPACE_PATH);
	});
});
