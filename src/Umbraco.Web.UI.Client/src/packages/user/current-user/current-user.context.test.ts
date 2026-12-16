import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UmbNotificationContext } from '@umbraco-cms/backoffice/notification';
import { UmbActionEventContext } from '@umbraco-cms/backoffice/action';
import { UmbEntityDeletedEvent, UmbEntityUpdatedEvent } from '@umbraco-cms/backoffice/entity-action';
import { UMB_USER_ENTITY_TYPE } from '@umbraco-cms/backoffice/user';
import { UMB_USER_GROUP_ENTITY_TYPE } from '@umbraco-cms/backoffice/user-group';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';
import { UmbCurrentUserContext } from './current-user.context.js';
import { UmbCurrentUserStore } from './repository/index.js';
import { UmbUserGroupDetailRepository } from '@umbraco-cms/backoffice/user-group';
import { UmbUserGroupDetailStore } from '../user-group/repository/detail/user-group-detail.store.js';

// Kitchen sink current user data
const CURRENT_USER_UNIQUE = '1e70f841-c261-413b-abb2-2d68cdb96094';
const CURRENT_USER_GROUP_UNIQUE = 'e5e7f6c8-7f9c-4b5b-8d5d-9e1e5a4f7e4d';
const OTHER_USER_UNIQUE = 'not-the-current-user';
const OTHER_GROUP_UNIQUE = 'not-a-group-the-user-is-in';
const UNRELATED_ENTITY_TYPE = 'unrelated-entity-type';

@customElement('umb-test-current-user-context-host')
class UmbTestCurrentUserContextHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	currentUserContext = new UmbCurrentUserContext(this);
	actionEventContext = new UmbActionEventContext(this);

	constructor() {
		super();
		new UmbCurrentUserStore(this);
		new UmbUserGroupDetailStore(this);
		new UmbNotificationContext(this);
	}

	async init() {
		await this.currentUserContext.load();
	}
}

describe('UmbCurrentUserContext', () => {
	let hostElement: UmbTestCurrentUserContextHostElement;
	let context: UmbCurrentUserContext;

	beforeAll(async () => {
		await useMockSet('kitchenSink');
	});

	beforeEach(async () => {
		hostElement = new UmbTestCurrentUserContextHostElement();
		document.body.appendChild(hostElement);
		context = hostElement.currentUserContext;
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	describe('before load', () => {
		it('getters return undefined', () => {
			expect(context.getName()).to.be.undefined;
			expect(context.getUnique()).to.be.undefined;
			expect(context.getEmail()).to.be.undefined;
		});
	});

	describe('after load', () => {
		beforeEach(async () => {
			await hostElement.init();
		});

		it('populates getters from the loaded user', () => {
			expect(context.getName()).to.equal('Administrator');
			expect(context.getUnique()).to.equal(CURRENT_USER_UNIQUE);
			expect(context.getEmail()).to.equal('admin@example.com');
			expect(context.getIsAdmin()).to.be.true;
			expect(context.getLanguageIsoCode()).to.equal('en-US');
		});

		describe('isUserCurrentUser', () => {
			it('returns true for the current user unique', async () => {
				expect(await context.isUserCurrentUser(CURRENT_USER_UNIQUE)).to.be.true;
			});

			it('returns false for a different user unique', async () => {
				expect(await context.isUserCurrentUser(OTHER_USER_UNIQUE)).to.be.false;
			});
		});

		describe('isCurrentUserAdmin', () => {
			it('returns true for an admin user', async () => {
				expect(await context.isCurrentUserAdmin()).to.be.true;
			});
		});

		describe('getAllowedSection', () => {
			it('returns the sections the user has access to', () => {
				expect(context.getAllowedSection()).to.be.an('array').that.is.not.empty;
			});
		});

		describe('entity updated events', () => {
			let loadCount: number;

			beforeEach(() => {
				loadCount = 0;
				const originalLoad = context.load.bind(context);
				context.load = async () => {
					loadCount++;
					return originalLoad();
				};
			});

			it('reloads when the current user entity is updated', async () => {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UMB_USER_ENTITY_TYPE, unique: CURRENT_USER_UNIQUE }),
				);
				await aTimeout(200);
				expect(loadCount).to.equal(1);
			});

			it('does not reload when a different user entity is updated', async () => {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UMB_USER_ENTITY_TYPE, unique: OTHER_USER_UNIQUE }),
				);
				await aTimeout(200);
				expect(loadCount).to.equal(0);
			});

			it('reloads when a user group the current user belongs to is updated', async () => {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UMB_USER_GROUP_ENTITY_TYPE, unique: CURRENT_USER_GROUP_UNIQUE }),
				);
				await aTimeout(200);
				expect(loadCount).to.equal(1);
			});

			it('does not reload when a user group the current user does not belong to is updated', async () => {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UMB_USER_GROUP_ENTITY_TYPE, unique: OTHER_GROUP_UNIQUE }),
				);
				await aTimeout(200);
				expect(loadCount).to.equal(0);
			});

			it('does not reload for unrelated entity types', async () => {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UNRELATED_ENTITY_TYPE, unique: CURRENT_USER_UNIQUE }),
				);
				await aTimeout(200);
				expect(loadCount).to.equal(0);
			});

			it('does not reload when unique is null for a user entity type', async () => {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UMB_USER_ENTITY_TYPE, unique: null }),
				);
				await aTimeout(200);
				expect(loadCount).to.equal(0);
			});

			it('does not reload when unique is null for a user group entity type', async () => {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UMB_USER_GROUP_ENTITY_TYPE, unique: null }),
				);
				await aTimeout(200);
				expect(loadCount).to.equal(0);
			});

			it('collapses multiple rapid events into a single load', async () => {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UMB_USER_ENTITY_TYPE, unique: CURRENT_USER_UNIQUE }),
				);
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UMB_USER_GROUP_ENTITY_TYPE, unique: CURRENT_USER_GROUP_UNIQUE }),
				);
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UMB_USER_ENTITY_TYPE, unique: CURRENT_USER_UNIQUE }),
				);
				await aTimeout(200);
				expect(loadCount).to.equal(1);
			});
		});

		describe('entity deleted events', () => {
			let loadCount: number;

			beforeEach(() => {
				loadCount = 0;
				const originalLoad = context.load.bind(context);
				context.load = async () => {
					loadCount++;
					return originalLoad();
				};
			});

			it('reloads when a user group the current user belongs to is deleted', async () => {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityDeletedEvent({ entityType: UMB_USER_GROUP_ENTITY_TYPE, unique: CURRENT_USER_GROUP_UNIQUE }),
				);
				await aTimeout(200);
				expect(loadCount).to.equal(1);
			});

			it('does not reload when a user group the current user does not belong to is deleted', async () => {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityDeletedEvent({ entityType: UMB_USER_GROUP_ENTITY_TYPE, unique: OTHER_GROUP_UNIQUE }),
				);
				await aTimeout(200);
				expect(loadCount).to.equal(0);
			});

			it('does not reload for unrelated entity types', async () => {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityDeletedEvent({ entityType: UNRELATED_ENTITY_TYPE, unique: CURRENT_USER_UNIQUE }),
				);
				await aTimeout(200);
				expect(loadCount).to.equal(0);
			});

			it('does not reload when unique is null for a user group entity type', async () => {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityDeletedEvent({ entityType: UMB_USER_GROUP_ENTITY_TYPE, unique: null }),
				);
				await aTimeout(200);
				expect(loadCount).to.equal(0);
			});
		});

		describe('reload fetches fresh data', () => {
			beforeEach(async () => {
				await useMockSet('kitchenSink');
			});

			it('reflects updated sections after a user group the current user belongs to is saved', async () => {
				expect(context.getAllowedSection()).to.include('Umb.Section.Users');

				const userGroupRepo = new UmbUserGroupDetailRepository(hostElement);
				const { data: userGroup } = await userGroupRepo.requestByUnique(CURRENT_USER_GROUP_UNIQUE);
				expect(userGroup).to.exist;

				await userGroupRepo.save({
					...userGroup!,
					sections: userGroup!.sections.filter((s) => s !== 'Umb.Section.Users'),
				});

				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UMB_USER_GROUP_ENTITY_TYPE, unique: CURRENT_USER_GROUP_UNIQUE }),
				);

				await aTimeout(200);

				expect(context.getAllowedSection()).to.not.include('Umb.Section.Users');
			});
		});

		describe('destroy', () => {
			it('removes event listeners so events no longer trigger a reload', async () => {
				let loadCount = 0;
				const originalLoad = context.load.bind(context);
				context.load = async () => {
					loadCount++;
					return originalLoad();
				};

				context.destroy();

				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UMB_USER_ENTITY_TYPE, unique: CURRENT_USER_UNIQUE }),
				);
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityDeletedEvent({ entityType: UMB_USER_GROUP_ENTITY_TYPE, unique: CURRENT_USER_GROUP_UNIQUE }),
				);

				await aTimeout(200);
				expect(loadCount).to.equal(0);
			});
		});
	});

	describe('when the user cannot be fetched', () => {
		const SIGNED_IN_USER = { id: '2c0d7b9e-5a7c-4c4f-9b8e-000000000002', name: 'Signed-in user' };

		let realFetch: typeof globalThis.fetch;
		let failuresLeft: number;
		let signedInUser: typeof SIGNED_IN_USER | undefined;

		function settle<T>(promise: Promise<T>, ms = 1000): Promise<{ outcome: string; value?: T }> {
			return Promise.race([
				promise.then(
					(value) => ({ outcome: 'resolved', value }),
					() => ({ outcome: 'rejected' }),
				),
				aTimeout(ms).then(() => ({ outcome: 'pending' })),
			]);
		}

		beforeEach(() => {
			failuresLeft = 0;
			signedInUser = undefined;

			realFetch = globalThis.fetch;
			globalThis.fetch = async (input: RequestInfo | URL, init?: RequestInit) => {
				const url = input instanceof Request ? input.url : String(input);
				if (!/\/user\/current(\?|$)/.test(url)) return realFetch(input, init);
				if (failuresLeft > 0) {
					failuresLeft--;
					return new Response(JSON.stringify({ title: 'Simulated failure', status: 500 }), {
						status: 500,
						headers: { 'Content-Type': 'application/problem+json' },
					});
				}
				const response = await realFetch(input, init);
				return signedInUser ? Response.json({ ...(await response.json()), ...signedInUser }) : response;
			};
		});

		afterEach(() => {
			globalThis.fetch = realFetch;
		});

		it('does not settle on the previously loaded user when fetching the current user fails', async () => {
			await hostElement.init();
			context.invalidate();
			signedInUser = SIGNED_IN_USER;
			failuresLeft = 1;

			const { outcome, value } = await settle(context.load().then(() => context.getUnique()));

			expect(value, 'load() resolved with the previously loaded user').to.not.equal(CURRENT_USER_UNIQUE);
			expect(outcome).to.equal('rejected');
		});

		it('rejects when the first load fails instead of never settling', async () => {
			failuresLeft = 1;

			const { outcome } = await settle(context.load());

			expect(outcome).to.equal('rejected');
			expect(context.getUnique()).to.be.undefined;
		});

		it('fetches the user again on the next load() after a failed load', async () => {
			await hostElement.init();
			context.invalidate();
			failuresLeft = 1;
			await settle(context.load());

			signedInUser = SIGNED_IN_USER;
			await settle(context.load());

			expect(context.getUnique()).to.equal(SIGNED_IN_USER.id);
			expect(context.getName()).to.equal(SIGNED_IN_USER.name);
		});

		it('logs a failed reload after the current user is updated', async () => {
			await hostElement.init();
			failuresLeft = 1;
			const logged: Array<unknown> = [];
			const realError = console.error;
			console.error = (message: unknown) => logged.push(message);
			try {
				hostElement.actionEventContext.dispatchEvent(
					new UmbEntityUpdatedEvent({ entityType: UMB_USER_ENTITY_TYPE, unique: CURRENT_USER_UNIQUE }),
				);
				await aTimeout(300);
			} finally {
				console.error = realError;
			}

			expect(logged).to.include('[UmbCurrentUserContext] Failed to reload the current user');
		});

		it('keeps the previously loaded user in state when loading it again fails', async () => {
			await hostElement.init();
			context.invalidate();
			failuresLeft = 1;

			await settle(context.load());

			expect(context.getUnique()).to.equal(CURRENT_USER_UNIQUE);
		});
	});

	describe('invalidate', () => {
		beforeEach(async () => {
			// Re-seed the mock data before loading, as earlier tests mutate the user group.
			await useMockSet('kitchenSink');
			await hostElement.init();
		});

		async function removeUsersSectionFromCurrentUserGroup() {
			const userGroupRepo = new UmbUserGroupDetailRepository(hostElement);
			const { data: userGroup } = await userGroupRepo.requestByUnique(CURRENT_USER_GROUP_UNIQUE);
			expect(userGroup).to.exist;

			await userGroupRepo.save({
				...userGroup!,
				sections: userGroup!.sections.filter((s) => s !== 'Umb.Section.Users'),
			});
		}

		it('load() reuses the previous load and does not re-fetch', async () => {
			expect(context.getAllowedSection()).to.include('Umb.Section.Users');

			await removeUsersSectionFromCurrentUserGroup();

			await context.load();

			expect(context.getAllowedSection()).to.include('Umb.Section.Users');
		});

		it('load() re-fetches after invalidate()', async () => {
			expect(context.getAllowedSection()).to.include('Umb.Section.Users');

			await removeUsersSectionFromCurrentUserGroup();

			context.invalidate();
			await context.load();

			expect(context.getAllowedSection()).to.not.include('Umb.Section.Users');
		});
	});
});
