import { UmbTrashableEntityWorkspaceController } from './trashable-entity-workspace.controller.js';
import { UMB_TRASHABLE_ENTITY_WORKSPACE_CONTEXT } from './trashable-entity-workspace.context-token.js';
import {
	UmbTestRecycleBinControllerHostElement,
	UmbTestTrashableEntityWorkspaceContext,
	stubHistory,
} from './trashable-entity-workspace-context.test-utils.js';
import { UMB_IS_TRASHED_ENTITY_CONTEXT } from '../contexts/is-trashed/constants.js';
import { UmbEntityRestoredFromRecycleBinEvent, UmbEntityTrashedEvent } from '../entity-action/index.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { UmbActionEventContext } from '@umbraco-cms/backoffice/action';
import { UmbContextProviderController } from '@umbraco-cms/backoffice/context-api';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';

describe('UmbTrashableEntityWorkspaceController', () => {
	let host: UmbTestRecycleBinControllerHostElement;
	let actionEventContext: UmbActionEventContext;
	let workspaceContext: UmbTestTrashableEntityWorkspaceContext;
	let context: UmbTrashableEntityWorkspaceController;
	let history: ReturnType<typeof stubHistory>;

	beforeEach(async () => {
		history = stubHistory();

		host = new UmbTestRecycleBinControllerHostElement();
		document.body.appendChild(host);

		actionEventContext = new UmbActionEventContext(host);
		workspaceContext = new UmbTestTrashableEntityWorkspaceContext(host);
		new UmbContextProviderController(host, UMB_TRASHABLE_ENTITY_WORKSPACE_CONTEXT, workspaceContext as never);

		context = new UmbTrashableEntityWorkspaceController(host);

		// The initial (undefined) `isTrashed` emission calls removeRule() once as a no-op baseline — clear it so
		// each test's assertions only see calls made by that test's own actions.
		await aTimeout(0);
		workspaceContext.readOnlyGuardRuleCalls.length = 0;
		workspaceContext.nameWriteGuardRuleCalls.length = 0;
	});

	afterEach(() => {
		history.restore();
		document.body.removeChild(host);
	});

	function dispatchTrashed(overrides?: Partial<UmbEntityModel>) {
		actionEventContext.dispatchEvent(
			new UmbEntityTrashedEvent({ unique: 'test-unique', entityType: 'test-entity-type', ...overrides }),
		);
	}

	function dispatchRestored(overrides?: Partial<UmbEntityModel>) {
		actionEventContext.dispatchEvent(
			new UmbEntityRestoredFromRecycleBinEvent({ unique: 'test-unique', entityType: 'test-entity-type', ...overrides }),
		);
	}

	describe('readonly guard', () => {
		it('adds a readonly rule when the workspace becomes trashed', async () => {
			workspaceContext.setIsTrashed(true);
			await aTimeout(0);

			expect(workspaceContext.readOnlyGuardRuleCalls).to.have.lengthOf(1);
			expect(workspaceContext.readOnlyGuardRuleCalls[0].action).to.equal('add');
			// `permitted: true` here means "permitted to be read-only" — i.e. locked.
			expect(workspaceContext.readOnlyGuardRuleCalls[0].permitted).to.be.true;
		});

		it('removes the readonly rule when the workspace is no longer trashed', async () => {
			workspaceContext.setIsTrashed(true);
			await aTimeout(0);
			workspaceContext.setIsTrashed(false);
			await aTimeout(0);

			const lastCall = workspaceContext.readOnlyGuardRuleCalls.at(-1);
			expect(lastCall?.action).to.equal('remove');
		});

		it('marks the entity as trashed via UMB_IS_TRASHED_ENTITY_CONTEXT', async () => {
			const isTrashedContext = await context.getContext(UMB_IS_TRASHED_ENTITY_CONTEXT);

			workspaceContext.setIsTrashed(true);
			await aTimeout(0);
			expect(isTrashedContext?.getIsTrashed()).to.be.true;

			workspaceContext.setIsTrashed(false);
			await aTimeout(0);
			expect(isTrashedContext?.getIsTrashed()).to.be.false;
		});

		it('resets the trashed state when the workspace becomes new', async () => {
			const isTrashedContext = await context.getContext(UMB_IS_TRASHED_ENTITY_CONTEXT);

			workspaceContext.setIsTrashed(true);
			await aTimeout(0);
			expect(isTrashedContext?.getIsTrashed()).to.be.true;

			workspaceContext.setIsNew(true);
			await aTimeout(0);
			expect(isTrashedContext?.getIsTrashed()).to.be.false;
		});
	});

	describe('optional guards', () => {
		it('does not throw when the workspace context does not implement either guard', async () => {
			const guardlessHost = new UmbTestRecycleBinControllerHostElement();
			document.body.appendChild(guardlessHost);

			const guardlessWorkspaceContext = new UmbTestTrashableEntityWorkspaceContext(guardlessHost);
			(guardlessWorkspaceContext as { readOnlyGuard?: unknown }).readOnlyGuard = undefined;
			(guardlessWorkspaceContext as { nameWriteGuard?: unknown }).nameWriteGuard = undefined;
			new UmbContextProviderController(guardlessHost, UMB_TRASHABLE_ENTITY_WORKSPACE_CONTEXT, guardlessWorkspaceContext as never);
			new UmbTrashableEntityWorkspaceController(guardlessHost);
			await aTimeout(0);

			guardlessWorkspaceContext.setIsTrashed(true);
			await aTimeout(0);
			guardlessWorkspaceContext.setIsTrashed(false);
			await aTimeout(0);

			document.body.removeChild(guardlessHost);
		});
	});

	describe('name write guard', () => {
		it('adds a name write rule when the workspace becomes trashed', async () => {
			workspaceContext.setIsTrashed(true);
			await aTimeout(0);

			expect(workspaceContext.nameWriteGuardRuleCalls).to.have.lengthOf(1);
			expect(workspaceContext.nameWriteGuardRuleCalls[0].action).to.equal('add');
			// `permitted: false` here means "not permitted to write" — i.e. blocked. The opposite polarity from
			// readOnlyGuard's rule, since a write guard's `permitted` means "permitted to write", not "read-only".
			expect(workspaceContext.nameWriteGuardRuleCalls[0].permitted).to.be.false;
		});

		it('removes the name write rule when the workspace is no longer trashed', async () => {
			workspaceContext.setIsTrashed(true);
			await aTimeout(0);
			workspaceContext.setIsTrashed(false);
			await aTimeout(0);

			const lastCall = workspaceContext.nameWriteGuardRuleCalls.at(-1);
			expect(lastCall?.action).to.equal('remove');
		});
	});

	describe('reload on trash/restore', () => {
		it('does not reload the workspace when the trashed entity matches (redirects instead)', async () => {
			workspaceContext.setNavigationParentItemPath('/test/edit/parent-unique');
			await aTimeout(0);

			dispatchTrashed();
			await aTimeout(0);

			expect(workspaceContext.reloadCallCount).to.equal(0);
		});

		it('reloads the workspace when the trashed entity matches and is hosted in a modal', async () => {
			workspaceContext.modalContext = { data: {} };

			dispatchTrashed();
			await aTimeout(0);

			expect(workspaceContext.reloadCallCount).to.equal(1);
		});

		it('reloads the workspace when the restored entity matches', async () => {
			dispatchRestored();
			await aTimeout(0);

			expect(workspaceContext.reloadCallCount).to.equal(1);
		});

		it('does not reload when the trashed unique does not match the open entity', async () => {
			dispatchTrashed({ unique: 'some-other-unique' });
			await aTimeout(0);

			expect(workspaceContext.reloadCallCount).to.equal(0);
		});

		it('does not reload when the trashed entity type does not match the open entity', async () => {
			dispatchTrashed({ entityType: 'some-other-entity-type' });
			await aTimeout(0);

			expect(workspaceContext.reloadCallCount).to.equal(0);
		});
	});

	describe('redirect on trash', () => {
		it('redirects to the workspace context own navigationParentItemPath', async () => {
			workspaceContext.setNavigationParentItemPath('/test/edit/parent-unique');
			await aTimeout(0);

			dispatchTrashed();

			expect(history.pushStateCalls).to.have.lengthOf(1);
			expect(history.pushStateCalls[0].url).to.equal('/test/edit/parent-unique');
			expect(history.replaceStateCalls).to.have.lengthOf(0);
			// Redirecting shouldn't also reload — reload() is for the modal (stay-put) case only.
			expect(workspaceContext.reloadCallCount).to.equal(0);
		});

		it('does not redirect when hosted in a modal, but still reloads', async () => {
			workspaceContext.modalContext = { data: {} };
			workspaceContext.setNavigationParentItemPath('/test/edit/parent-unique');
			await aTimeout(0);

			dispatchTrashed();
			await aTimeout(0);

			expect(workspaceContext.reloadCallCount).to.equal(1);
			expect(history.pushStateCalls).to.have.lengthOf(0);
			expect(history.replaceStateCalls).to.have.lengthOf(0);
		});

		it('discards local changes before redirecting, so the redirect is not interrupted by unsaved changes', async () => {
			workspaceContext.setNavigationParentItemPath('/test/edit/parent-unique');
			await aTimeout(0);

			dispatchTrashed();

			expect(workspaceContext.resetDataCallCount).to.equal(1);
			expect(history.pushStateCalls).to.have.lengthOf(1);
			expect(history.pushStateCalls[0].url).to.equal('/test/edit/parent-unique');
			expect(workspaceContext.reloadCallCount).to.equal(0);
		});

		it('does not redirect for a restored entity', async () => {
			workspaceContext.setNavigationParentItemPath('/test/edit/parent-unique');
			await aTimeout(0);

			dispatchRestored();

			expect(history.pushStateCalls).to.have.lengthOf(0);
			expect(history.replaceStateCalls).to.have.lengthOf(0);
		});

		it('does not redirect when a different entity was trashed', async () => {
			workspaceContext.setNavigationParentItemPath('/test/edit/parent-unique');
			await aTimeout(0);

			dispatchTrashed({ unique: 'some-other-unique' });

			expect(history.pushStateCalls).to.have.lengthOf(0);
			expect(history.replaceStateCalls).to.have.lengthOf(0);
		});

		it('uses the path captured when the trashed event is handled, unaffected by a later change to the context', async () => {
			workspaceContext.setNavigationParentItemPath('/test/edit/original-parent');
			await aTimeout(0);

			dispatchTrashed();
			workspaceContext.setNavigationParentItemPath('/test/edit/changed-afterwards');

			expect(history.pushStateCalls).to.have.lengthOf(1);
			expect(history.pushStateCalls[0].url).to.equal('/test/edit/original-parent');
		});
	});

	describe('redirect failure', () => {
		it('falls back to reloading in place when no navigation parent item path is available', async () => {
			// `navigationParentItemPath` is left unset on `failWorkspaceContext` — this must not be silently
			// treated as "redirect to nowhere".
			const failHost = new UmbTestRecycleBinControllerHostElement();
			document.body.appendChild(failHost);

			const failActionEventContext = new UmbActionEventContext(failHost);
			const failWorkspaceContext = new UmbTestTrashableEntityWorkspaceContext(failHost);
			new UmbContextProviderController(failHost, UMB_TRASHABLE_ENTITY_WORKSPACE_CONTEXT, failWorkspaceContext as never);
			new UmbTrashableEntityWorkspaceController(failHost);
			await aTimeout(0);

			failActionEventContext.dispatchEvent(
				new UmbEntityTrashedEvent({ unique: 'test-unique', entityType: 'test-entity-type' }),
			);
			await aTimeout(0);

			expect(failWorkspaceContext.reloadCallCount).to.equal(1);
			expect(history.pushStateCalls).to.have.lengthOf(0);
			expect(history.replaceStateCalls).to.have.lengthOf(0);

			document.body.removeChild(failHost);
		});
	});

	describe('destroy', () => {
		it('stops reacting to trash events once destroyed', async () => {
			context.destroy();

			dispatchTrashed();
			await aTimeout(0);

			expect(workspaceContext.reloadCallCount).to.equal(0);
		});
	});
});
