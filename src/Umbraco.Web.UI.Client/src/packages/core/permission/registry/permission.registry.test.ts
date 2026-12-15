import { UMB_GLOBAL_PERMISSION_TYPE } from '../constants.js';
import type { UmbPermission, UmbPermissionConfig, UmbPermissionDecision } from '../types.js';
import { UmbPermissionRegistry } from './permission.registry.js';
import {
	createTestEvaluatorClass,
	UmbTestPermissionHostElement,
	UmbTestSubscriptionCountingPermissionRegistry,
	waitFor,
	withoutConsoleError,
} from './permission.test-utils.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { expect } from '@open-wc/testing';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { Subscription } from '@umbraco-cms/backoffice/external/rxjs';

const READ = 'Test.Read';
const UPDATE = 'Test.Update';
const DELETE = 'Test.Delete';
const TEST_TYPE = 'test-type';
const OTHER_TYPE = 'test-other-type';
const LOCKED = { title: 'Locked', detail: 'The thing is locked.' };
const ARCHIVED = { title: 'Archived', detail: 'Restore it first.' };

describe('UmbPermissionRegistry', () => {
	let host: UmbTestPermissionHostElement;
	let registry: UmbPermissionRegistry;
	let aliases: Array<string>;
	let subscriptions: Array<Subscription>;

	beforeEach(() => {
		host = new UmbTestPermissionHostElement();
		registry = new UmbPermissionRegistry();
		aliases = [];
		subscriptions = [];
	});

	afterEach(() => {
		subscriptions.forEach((subscription) => subscription.unsubscribe());
		host.destroy();
		umbExtensionsRegistry.unregisterMany(aliases);
	});

	/**
	 * Registers an evaluator for the type, and a permission of the type that mentions the verbs, so that checks of
	 * those verbs involve the evaluator.
	 * @param {Array<string>} mentionedVerbs - The verbs a permission of the type mentions.
	 * @param {string} forPermissionType - The type the evaluator reads.
	 * @returns {ReturnType<typeof createTestEvaluatorClass>} The evaluator class.
	 */
	function registerEvaluator(mentionedVerbs: Array<string>, forPermissionType = TEST_TYPE) {
		const api = createTestEvaluatorClass();
		const alias = `Test.PermissionTypeEvaluator.${aliases.length}`;
		umbExtensionsRegistry.register({ type: 'permissionTypeEvaluator', alias, name: alias, forPermissionType, api });
		aliases.push(alias);
		if (mentionedVerbs.length > 0) {
			registry.setSource(`Test.Mention.${alias}`, [{ type: forPermissionType, allow: mentionedVerbs }]);
		}
		return api;
	}

	function observePermissionsOfType(type: string) {
		const results: Array<Array<UmbPermission> | undefined> = [];
		subscriptions.push(registry.permissionsOfType(type).subscribe((permissions) => results.push(permissions)));
		return results;
	}

	function observeDecisions(config: UmbPermissionConfig) {
		const decisions: Array<UmbPermissionDecision> = [];
		subscriptions.push(registry.permissionDecision(host, config).subscribe((decision) => decisions.push(decision)));
		return decisions;
	}

	describe('setSource', () => {
		it('adds the permissions of a source', () => {
			const results = observePermissionsOfType(TEST_TYPE);
			registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [READ] }]);

			expect(results.at(-1)).to.deep.equal([{ type: TEST_TYPE, allow: [READ] }]);
		});

		it('replaces the permissions of a source when it is set again', () => {
			const results = observePermissionsOfType(TEST_TYPE);
			registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [READ] }]);
			registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [UPDATE] }]);

			expect(results.at(-1)).to.deep.equal([{ type: TEST_TYPE, allow: [UPDATE] }]);
		});

		it('ignores permissions without a type and warns', () => {
			const results = observePermissionsOfType('');
			const warnings: Array<unknown> = [];
			const originalWarn = console.warn;
			console.warn = (...args: Array<unknown>) => warnings.push(args);

			try {
				// @ts-expect-error - JavaScript and JSON callers can leave out the type.
				registry.setSource('Test.Source', [{ allow: [READ] }, { type: '', allow: [READ] }]);
			} finally {
				console.warn = originalWarn;
			}

			expect(warnings).to.have.lengthOf(2);
			expect(results).to.deep.equal([[]]);
		});

		it('is undefined while a source is pending', () => {
			const results = observePermissionsOfType(TEST_TYPE);
			registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [READ] }]);
			registry.setSource('Test.Pending', undefined);

			expect(results.at(-1)).to.be.undefined;
		});

		it('replaces a pending source with the permissions it sets', () => {
			const results = observePermissionsOfType(TEST_TYPE);
			registry.setSource('Test.Pending', undefined);
			registry.setSource('Test.Pending', [{ type: TEST_TYPE, allow: [UPDATE] }]);

			expect(results.at(-1)).to.deep.equal([{ type: TEST_TYPE, allow: [UPDATE] }]);
		});
	});

	describe('removeSource', () => {
		it('removes the permissions of a source', () => {
			const results = observePermissionsOfType(TEST_TYPE);
			registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [READ] }]);
			registry.removeSource('Test.Source');

			expect(results.at(-1)).to.deep.equal([]);
		});

		it('keeps the permissions of other sources', () => {
			const results = observePermissionsOfType(TEST_TYPE);
			registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [READ] }]);
			registry.setSource('Test.Other', [{ type: TEST_TYPE, allow: [UPDATE] }]);
			registry.removeSource('Test.Source');

			expect(results.at(-1)).to.deep.equal([{ type: TEST_TYPE, allow: [UPDATE] }]);
		});
	});

	describe('permissionsOfType', () => {
		it('returns the permissions of one type from every source', () => {
			const first = { type: TEST_TYPE, allow: [READ] };
			const second = { type: TEST_TYPE, deny: [UPDATE] };
			registry.setSource('Test.First', [first, { type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
			registry.setSource('Test.Second', [second]);

			expect(observePermissionsOfType(TEST_TYPE)).to.deep.equal([[first, second]]);
		});

		it('updates when the permissions of the type change, and not when other types change', () => {
			const results = observePermissionsOfType(TEST_TYPE);

			registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [READ] }]);
			registry.setSource('Test.Other', [{ type: OTHER_TYPE, allow: [READ] }]);
			registry.removeSource('Test.Source');

			expect(results).to.deep.equal([[], [{ type: TEST_TYPE, allow: [READ] }], []]);
		});

		it('returns permissions that cannot be changed, since every check of the type shares them', () => {
			registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [READ] }]);

			const [permissions] = observePermissionsOfType(TEST_TYPE);

			expect(Object.isFrozen(permissions)).to.be.true;
			expect(Object.isFrozen(permissions?.[0])).to.be.true;
			expect(Object.isFrozen(permissions?.[0].allow)).to.be.true;
		});
	});

	describe('evaluators', () => {
		it('receive permissions they cannot change, so one evaluator cannot alter what another receives', async () => {
			const api = registerEvaluator([READ]);
			observeDecisions({ allOf: [READ] });
			observeDecisions({ allOf: [READ] });

			await waitFor(() => api.instances.length === 2 && api.instances.every((instance) => instance.askedVerbs));

			const [first, second] = api.instances.map((instance) => instance.receivedPermissions.at(-1));
			expect(Object.isFrozen(first)).to.be.true;
			expect(Object.isFrozen(second)).to.be.true;
			expect(() => first?.push({ type: TEST_TYPE, allow: [UPDATE] })).to.throw();
			expect(second).to.deep.equal([{ type: TEST_TYPE, allow: [READ] }]);
		});
	});

	const methods: Array<{
		name: string;
		getDecision: (registry: UmbPermissionRegistry, config: UmbPermissionConfig) => Promise<UmbPermissionDecision>;
	}> = [
		{
			name: 'permissionDecision',
			getDecision: (registry, config) =>
				new Promise((resolve) => {
					subscriptions.push(
						registry.permissionDecision(host, config).subscribe((decision) => {
							if (decision.permitted !== undefined) resolve(decision);
						}),
					);
				}),
		},
		{
			name: 'getPermissionDecision',
			getDecision: (registry, config) => registry.getPermissionDecision(host, config),
		},
	];

	for (const method of methods) {
		describe(`${method.name} decides`, () => {
			const getDecision = (config: UmbPermissionConfig) => method.getDecision(registry, config);

			describe('with global permissions', () => {
				it('denies by default', async () => {
					expect(await getDecision({ allOf: [READ] })).to.deep.equal({ permitted: false, denyReasons: [] });
				});

				it('permits an allowed verb', async () => {
					registry.setSource('Test.Source', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);

					expect(await getDecision({ allOf: [READ] })).to.deep.equal({ permitted: true, denyReasons: [] });
				});

				it('lets a deny win over an allow from another source', async () => {
					registry.setSource('Test.Allow', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
					registry.setSource('Test.Deny', [{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [READ], denyReason: LOCKED }]);

					expect(await getDecision({ allOf: [READ] })).to.deep.equal({ permitted: false, denyReasons: [LOCKED] });
				});

				it('lets a deny win over an allow in the same permission', async () => {
					registry.setSource('Test.Source', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ], deny: [READ] }]);

					expect((await getDecision({ allOf: [READ] })).permitted).to.be.false;
				});

				it('ignores permissions of other types', async () => {
					registry.setSource('Test.Source', [{ type: OTHER_TYPE, allow: [READ] }]);

					expect((await getDecision({ allOf: [READ] })).permitted).to.be.false;
				});

				it('ignores the permissions of a removed source', async () => {
					registry.setSource('Test.Source', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
					registry.removeSource('Test.Source');

					expect((await getDecision({ allOf: [READ] })).permitted).to.be.false;
				});
			});

			describe('with a config', () => {
				beforeEach(() => {
					registry.setSource('Test.Source', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ, UPDATE] }]);
				});

				const cases: Array<{ config: UmbPermissionConfig; expected: boolean }> = [
					{ config: {}, expected: false },
					{ config: { allOf: [], oneOf: [] }, expected: false },
					{ config: { allOf: [READ, UPDATE] }, expected: true },
					{ config: { allOf: [READ, DELETE] }, expected: false },
					{ config: { oneOf: [DELETE, UPDATE] }, expected: true },
					{ config: { oneOf: [DELETE] }, expected: false },
					{ config: { allOf: [READ], oneOf: [DELETE, UPDATE] }, expected: true },
					{ config: { allOf: [READ], oneOf: [DELETE] }, expected: false },
					{ config: { allOf: [DELETE], oneOf: [READ] }, expected: false },
				];

				for (const { config, expected } of cases) {
					it(`is ${expected ? '' : 'not '}permitted for ${JSON.stringify(config)} when Read and Update are allowed`, async () => {
						expect((await getDecision(config)).permitted).to.equal(expected);
					});
				}
			});

			describe('deny reasons', () => {
				it('returns the reasons of the global denies that blocked a verb, once each', async () => {
					const otherReason = { title: 'Other' };
					registry.setSource('Test.Source', [
						{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [READ, UPDATE], denyReason: LOCKED },
						{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [UPDATE], denyReason: otherReason },
					]);

					expect((await getDecision({ allOf: [READ, UPDATE] })).denyReasons).to.deep.equal([LOCKED, otherReason]);
				});

				it('returns no reason for a global deny without one', async () => {
					registry.setSource('Test.Source', [{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [READ] }]);

					expect(await getDecision({ allOf: [READ] })).to.deep.equal({ permitted: false, denyReasons: [] });
				});

				it('returns the reasons of the denying evaluator results, once each', async () => {
					const evaluator = registerEvaluator([READ, UPDATE]);
					const decision = getDecision({ allOf: [READ, UPDATE] });
					await waitFor(() => evaluator.instances.length === 1);
					evaluator.instances[0].resultsState.setValue({
						[READ]: { permitted: false, denyReasons: [LOCKED] },
						[UPDATE]: { permitted: false, denyReasons: [LOCKED] },
					});

					expect((await decision).denyReasons).to.deep.equal([LOCKED]);
				});

				it('returns no reasons when the decision is permitted', async () => {
					registry.setSource('Test.Source', [
						{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] },
						{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [UPDATE], denyReason: LOCKED },
					]);

					expect(await getDecision({ oneOf: [READ, UPDATE] })).to.deep.equal({ permitted: true, denyReasons: [] });
				});
			});

			describe('with evaluators', () => {
				it('grants a verb an evaluator permits', async () => {
					const evaluator = registerEvaluator([READ]);
					const decision = getDecision({ allOf: [READ] });
					await waitFor(() => evaluator.instances.length === 1);
					evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: true } });

					expect(await decision).to.deep.equal({ permitted: true, denyReasons: [] });
				});

				it('denies a verb an evaluator denies, even when a global permission allows it', async () => {
					registry.setSource('Test.Global', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
					const evaluator = registerEvaluator([READ]);
					const decision = getDecision({ allOf: [READ] });
					await waitFor(() => evaluator.instances.length === 1);
					evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: false, denyReasons: [LOCKED] } });

					expect(await decision).to.deep.equal({ permitted: false, denyReasons: [LOCKED] });
				});

				it('requires every evaluator with a result to permit', async () => {
					const first = registerEvaluator([READ]);
					const second = registerEvaluator([READ], OTHER_TYPE);
					const decision = getDecision({ allOf: [READ] });
					await waitFor(() => first.instances.length === 1 && second.instances.length === 1);
					first.instances[0].resultsState.setValue({ [READ]: { permitted: true } });
					second.instances[0].resultsState.setValue({ [READ]: { permitted: false } });

					expect((await decision).permitted).to.be.false;
				});

				it('lets a global deny decide without waiting for evaluators', async () => {
					registry.setSource('Test.Global', [{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [READ], denyReason: LOCKED }]);
					registerEvaluator([READ]);

					expect(await getDecision({ allOf: [READ] })).to.deep.equal({ permitted: false, denyReasons: [LOCKED] });
				});

				it('falls back to global permissions when no evaluator has a result', async () => {
					registry.setSource('Test.Global', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
					const evaluator = registerEvaluator([READ, UPDATE]);
					const decision = getDecision({ allOf: [READ] });
					await waitFor(() => evaluator.instances.length === 1);
					evaluator.instances[0].resultsState.setValue({});

					expect((await decision).permitted).to.be.true;
				});

				it('denies by default when no evaluator has a result and no global permission allows the verb', async () => {
					const evaluator = registerEvaluator([READ]);
					const decision = getDecision({ allOf: [READ] });
					await waitFor(() => evaluator.instances.length === 1);
					evaluator.instances[0].resultsState.setValue({});

					expect(await decision).to.deep.equal({ permitted: false, denyReasons: [] });
				});

				it("ignores results for verbs its type's permissions don't mention", async () => {
					const evaluator = registerEvaluator([READ]);
					const decision = getDecision({ oneOf: [READ, DELETE] });
					await waitFor(() => evaluator.instances.length === 1);
					evaluator.instances[0].resultsState.setValue({
						[READ]: { permitted: false },
						[DELETE]: { permitted: true },
					});

					expect((await decision).permitted).to.be.false;
				});

				it('is denied as soon as an evaluator denies, before others have answered', async () => {
					const first = registerEvaluator([READ]);
					registerEvaluator([READ], OTHER_TYPE);
					const decision = getDecision({ allOf: [READ] });
					await waitFor(() => first.instances.length === 1);
					first.instances[0].resultsState.setValue({ [READ]: { permitted: false } });

					expect((await decision).permitted).to.be.false;
				});

				it('is denied as soon as one verb of allOf is denied, before an evaluator has answered', async () => {
					registry.setSource('Test.Global', [{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [UPDATE] }]);
					registerEvaluator([READ]);

					expect((await getDecision({ allOf: [READ, UPDATE] })).permitted).to.be.false;
				});

				it('is permitted as soon as one verb of oneOf is permitted, before an evaluator has answered', async () => {
					registry.setSource('Test.Global', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [UPDATE] }]);
					registerEvaluator([READ]);

					expect((await getDecision({ oneOf: [READ, UPDATE] })).permitted).to.be.true;
				});

				it('waits for an evaluator when no verb of oneOf is permitted', async () => {
					const evaluator = registerEvaluator([READ]);
					let resolved: UmbPermissionDecision | undefined;
					getDecision({ oneOf: [READ, UPDATE] }).then((decision) => (resolved = decision));
					await waitFor(() => evaluator.instances.length === 1);
					await new Promise((resolve) => setTimeout(resolve, 20));

					expect(resolved).to.be.undefined;

					evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: false } });
					await waitFor(() => resolved !== undefined);

					expect(resolved?.permitted).to.be.false;
				});

				it('gives an evaluator the permissions of its type, and asks for every requested verb', async () => {
					const ownPermission = { type: TEST_TYPE, allow: [READ] };
					registry.setSource('Test.Source', [
						ownPermission,
						{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] },
						{ type: OTHER_TYPE, allow: [READ] },
					]);
					const evaluator = registerEvaluator([]);
					getDecision({ oneOf: [READ, DELETE] });
					await waitFor(() => evaluator.instances[0]?.askedVerbs !== undefined);

					expect(evaluator.instances[0].permissionsWhenAsked).to.deep.equal([ownPermission]);
					expect(evaluator.instances[0].askedVerbs).to.deep.equal([READ, DELETE]);
				});

				it('creates the evaluators on the host', async () => {
					const evaluator = registerEvaluator([READ]);
					getDecision({ allOf: [READ] });
					await waitFor(() => evaluator.instances.length === 1);

					expect(evaluator.instances[0].getHostElement()).to.equal(host);
				});

				it("never creates an evaluator whose type's permissions mention none of the requested verbs", async () => {
					const evaluator = registerEvaluator([UPDATE]);
					registry.setSource('Test.Global', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);

					expect((await getDecision({ allOf: [READ] })).permitted).to.be.true;
					expect(evaluator.instances).to.have.lengthOf(0);
				});

				it('denies the verbs of an evaluator that cannot be created', async () => {
					registry.setSource('Test.Global', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
					const alias = 'Test.PermissionTypeEvaluator.Broken';
					umbExtensionsRegistry.register({
						type: 'permissionTypeEvaluator',
						alias,
						name: alias,
						forPermissionType: TEST_TYPE,
						api: () => Promise.reject(new Error('Not found')),
					});
					aliases.push(alias);
					registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [READ] }]);

					await withoutConsoleError(async () => {
						expect((await getDecision({ allOf: [READ] })).permitted).to.be.false;
					});
				});

				it('ignores permissions of a type no evaluator reads', async () => {
					registry.setSource('Test.Source', [{ type: 'test-unread-type', allow: [READ] }]);

					expect((await getDecision({ allOf: [READ] })).permitted).to.be.false;
				});
			});
		});
	}

	describe('permissionDecision', () => {
		it('updates when the permissions change', () => {
			const decisions = observeDecisions({ allOf: [READ] });

			registry.setSource('Test.Allow', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
			registry.setSource('Test.Deny', [{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [READ], denyReason: LOCKED }]);
			registry.removeSource('Test.Deny');

			expect(decisions).to.deep.equal([
				{ permitted: false, denyReasons: [] },
				{ permitted: true, denyReasons: [] },
				{ permitted: false, denyReasons: [LOCKED] },
				{ permitted: true, denyReasons: [] },
			]);
		});

		it('does not emit when a change leaves the decision the same', () => {
			const decisions = observeDecisions({ allOf: [READ] });

			registry.setSource('Test.Source', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [UPDATE] }]);

			expect(decisions).to.have.lengthOf(1);
		});

		it('is undefined, without deny reasons, until the evaluators involved have answered', async () => {
			registry.setSource('Test.Source', [{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [UPDATE], denyReason: LOCKED }]);
			const evaluator = registerEvaluator([READ]);
			const decisions = observeDecisions({ oneOf: [READ, UPDATE] });
			await waitFor(() => evaluator.instances.length === 1);

			expect(decisions.at(-1)).to.deep.equal({ permitted: undefined, denyReasons: [] });

			evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: true } });

			expect(decisions.at(-1)).to.deep.equal({ permitted: true, denyReasons: [] });
		});

		it('is undefined while a source is pending, until it sets its permissions', () => {
			registry.setSource('Test.Source', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
			registry.setSource('Test.Pending', undefined);
			const decisions = observeDecisions({ allOf: [READ] });

			expect(decisions.at(-1)).to.deep.equal({ permitted: undefined, denyReasons: [] });

			registry.setSource('Test.Pending', []);

			expect(decisions.at(-1)).to.deep.equal({ permitted: true, denyReasons: [] });
		});

		it('waits for a pending source before a global deny decides', () => {
			registry.setSource('Test.Source', [{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [READ], denyReason: LOCKED }]);
			registry.setSource('Test.Pending', undefined);
			const decisions = observeDecisions({ allOf: [READ] });

			expect(decisions.at(-1)).to.deep.equal({ permitted: undefined, denyReasons: [] });

			registry.setSource('Test.Pending', []);

			expect(decisions.at(-1)).to.deep.equal({ permitted: false, denyReasons: [LOCKED] });
		});

		it('gives an evaluator no permissions until every source has set them', async () => {
			const evaluator = registerEvaluator([READ]);
			registry.setSource('Test.Pending', undefined);
			const decisions = observeDecisions({ allOf: [READ] });
			await new Promise((resolve) => setTimeout(resolve, 20));

			expect(evaluator.instances).to.have.lengthOf(0);
			expect(decisions.at(-1)).to.deep.equal({ permitted: undefined, denyReasons: [] });

			registry.setSource('Test.Pending', [{ type: TEST_TYPE, deny: [READ] }]);
			await waitFor(() => evaluator.instances.length === 1);

			expect(evaluator.instances[0].receivedPermissions).to.deep.equal([
				[
					{ type: TEST_TYPE, allow: [READ] },
					{ type: TEST_TYPE, deny: [READ] },
				],
			]);
		});

		it('does not let a denying evaluator result decide while a source is pending, since the source can change it', async () => {
			const evaluator = registerEvaluator([READ]);
			const decisions = observeDecisions({ allOf: [READ] });
			await waitFor(() => evaluator.instances.length === 1);
			evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: false, denyReasons: [LOCKED] } });
			registry.setSource('Test.Pending', undefined);

			expect(decisions.at(-1)).to.deep.equal({ permitted: undefined, denyReasons: [] });
		});

		it('holds every decision back when a source becomes pending after the decisions have settled, and decides again once it has answered', async () => {
			registry.setSource('Test.Global', [
				{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ], deny: [DELETE], denyReason: LOCKED },
			]);
			const evaluator = registerEvaluator([UPDATE]);
			const read = observeDecisions({ allOf: [READ] });
			const update = observeDecisions({ allOf: [UPDATE] });
			const remove = observeDecisions({ allOf: [DELETE] });
			await waitFor(() => evaluator.instances.length === 1);
			evaluator.instances[0].resultsState.setValue({ [UPDATE]: { permitted: false, denyReasons: [ARCHIVED] } });

			expect(read.at(-1)).to.deep.equal({ permitted: true, denyReasons: [] });
			expect(update.at(-1)).to.deep.equal({ permitted: false, denyReasons: [ARCHIVED] });
			expect(remove.at(-1)).to.deep.equal({ permitted: false, denyReasons: [LOCKED] });

			registry.setSource('Test.Late', undefined);

			expect(read.at(-1)).to.deep.equal({ permitted: undefined, denyReasons: [] });
			expect(update.at(-1)).to.deep.equal({ permitted: undefined, denyReasons: [] });
			expect(remove.at(-1)).to.deep.equal({ permitted: undefined, denyReasons: [] });

			registry.setSource('Test.Late', [{ type: TEST_TYPE, allow: [UPDATE] }]);

			expect(evaluator.instances[0].receivedPermissions.at(-1)).to.deep.include({ type: TEST_TYPE, allow: [UPDATE] });

			evaluator.instances[0].resultsState.setValue({ [UPDATE]: { permitted: true } });

			expect(read.at(-1)).to.deep.equal({ permitted: true, denyReasons: [] });
			expect(update.at(-1)).to.deep.equal({ permitted: true, denyReasons: [] });
			expect(remove.at(-1)).to.deep.equal({ permitted: false, denyReasons: [LOCKED] });
		});

		it('stops waiting for a pending source once it is removed', () => {
			registry.setSource('Test.Source', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
			registry.setSource('Test.Pending', undefined);
			const decisions = observeDecisions({ allOf: [READ] });
			registry.removeSource('Test.Pending');

			expect(decisions.at(-1)).to.deep.equal({ permitted: true, denyReasons: [] });
		});

		it('lets a global deny win over a permitting evaluator result', async () => {
			registry.setSource('Test.Global', [{ type: UMB_GLOBAL_PERMISSION_TYPE, deny: [READ], denyReason: LOCKED }]);
			const evaluator = registerEvaluator([READ]);
			const decisions = observeDecisions({ allOf: [READ] });
			await waitFor(() => evaluator.instances.length === 1);
			evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: true } });

			expect(decisions).to.deep.equal([{ permitted: false, denyReasons: [LOCKED] }]);
		});

		it('updates when an evaluator result changes', async () => {
			const evaluator = registerEvaluator([READ]);
			const decisions = observeDecisions({ allOf: [READ] });
			await waitFor(() => evaluator.instances.length === 1);
			evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: true } });
			evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: false } });

			expect(decisions.map((decision) => decision.permitted)).to.deep.equal([undefined, true, false]);
		});

		it('gives an evaluator its permissions again when they change, and not when other types change', async () => {
			const allowing = { type: TEST_TYPE, allow: [READ] };
			registry.setSource('Test.Source', [allowing]);
			const evaluator = registerEvaluator([]);
			observeDecisions({ allOf: [READ] });
			await waitFor(() => evaluator.instances[0]?.askedVerbs !== undefined);
			const denying = { type: TEST_TYPE, deny: [READ] };
			registry.setSource('Test.Source', [denying]);
			registry.setSource('Test.Other', [{ type: OTHER_TYPE, allow: [READ] }]);

			expect(evaluator.instances[0].receivedPermissions).to.deep.equal([[allowing], [denying]]);
		});

		it('creates an evaluator once a permission of its type mentions a requested verb', async () => {
			const evaluator = registerEvaluator([]);
			observeDecisions({ allOf: [READ] });
			await new Promise((resolve) => setTimeout(resolve, 20));

			expect(evaluator.instances).to.have.lengthOf(0);

			registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [READ] }]);
			await waitFor(() => evaluator.instances.length === 1);
		});

		it('involves an evaluator for a verb that only a deny of its type mentions', async () => {
			registry.setSource('Test.Source', [{ type: TEST_TYPE, deny: [READ] }]);
			const evaluator = registerEvaluator([]);
			observeDecisions({ allOf: [READ] });

			await waitFor(() => evaluator.instances.length === 1);
		});

		it("destroys the evaluator once its type's permissions mention none of the requested verbs, and decides without it", async () => {
			registry.setSource('Test.Global', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
			registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [READ] }]);
			const evaluator = registerEvaluator([]);
			const decisions = observeDecisions({ allOf: [READ] });
			await waitFor(() => evaluator.instances.length === 1);
			evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: false } });

			expect(decisions.at(-1)?.permitted).to.be.false;

			registry.removeSource('Test.Source');

			expect(evaluator.instances[0].destroyed).to.be.true;
			expect(decisions.at(-1)?.permitted).to.be.true;
		});

		it("counts an evaluator result once its type's permissions mention the verb, keeping the evaluator", async () => {
			registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [READ] }]);
			const evaluator = registerEvaluator([]);
			const decisions = observeDecisions({ allOf: [READ, UPDATE] });
			await waitFor(() => evaluator.instances.length === 1);
			evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: true }, [UPDATE]: { permitted: true } });

			expect(decisions.at(-1)?.permitted).to.be.false;

			registry.setSource('Test.Source', [{ type: TEST_TYPE, allow: [READ, UPDATE] }]);

			expect(decisions.at(-1)?.permitted).to.be.true;
			expect(evaluator.instances).to.have.lengthOf(1);
		});

		it('uses an evaluator that is registered after the check started', async () => {
			registry.setSource('Test.Global', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
			const decisions = observeDecisions({ allOf: [READ] });

			expect(decisions.at(-1)?.permitted).to.be.true;

			const evaluator = registerEvaluator([READ]);
			await waitFor(() => evaluator.instances.length === 1);
			evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: false } });

			expect(decisions.at(-1)?.permitted).to.be.false;
		});

		it('keeps existing evaluators when another evaluator is registered', async () => {
			const first = registerEvaluator([READ]);
			observeDecisions({ allOf: [READ] });
			await waitFor(() => first.instances.length === 1);
			const second = registerEvaluator([READ], OTHER_TYPE);
			await waitFor(() => second.instances.length === 1);

			expect(first.instances).to.have.lengthOf(1);
			expect(first.instances[0].destroyed).to.be.false;
		});

		it('destroys the evaluator of an unregistered manifest and decides without it', async () => {
			registry.setSource('Test.Global', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
			const evaluator = registerEvaluator([READ]);
			const decisions = observeDecisions({ allOf: [READ] });
			await waitFor(() => evaluator.instances.length === 1);
			evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: false } });

			expect(decisions.at(-1)?.permitted).to.be.false;

			umbExtensionsRegistry.unregister(aliases[0]);

			expect(evaluator.instances[0].destroyed).to.be.true;
			expect(decisions.at(-1)?.permitted).to.be.true;
		});

		it('stops passing permissions on to the evaluator of an unregistered manifest, and does not create it again', async () => {
			const errors: Array<unknown> = [];
			const onError = (event: ErrorEvent) => {
				errors.push(event.error);
				event.preventDefault();
			};
			window.addEventListener('error', onError);

			try {
				const allowing = { type: TEST_TYPE, allow: [READ] };
				registry.setSource('Test.Source', [allowing]);
				const evaluator = registerEvaluator([]);
				observeDecisions({ allOf: [READ] });
				await waitFor(() => evaluator.instances[0]?.askedVerbs !== undefined);
				umbExtensionsRegistry.unregister(aliases[0]);
				registry.setSource('Test.Source', [{ type: TEST_TYPE, deny: [READ] }]);
				await new Promise((resolve) => setTimeout(resolve, 20));

				expect(evaluator.instances[0].receivedPermissions).to.deep.equal([[allowing]]);
				expect(evaluator.instances).to.have.lengthOf(1);
			} finally {
				window.removeEventListener('error', onError);
			}

			expect(errors).to.deep.equal([]);
		});

		it('keeps its evaluators after the subscription ends, until the host is destroyed', async () => {
			const evaluator = registerEvaluator([READ]);
			const subscription = registry.permissionDecision(host, { allOf: [READ] }).subscribe();
			await waitFor(() => evaluator.instances.length === 1);
			subscription.unsubscribe();

			expect(evaluator.instances[0].destroyed).to.be.false;

			host.destroy();

			expect(evaluator.instances[0].destroyed).to.be.true;
		});

		it('creates separate evaluators for each call', async () => {
			const evaluator = registerEvaluator([READ]);
			observeDecisions({ allOf: [READ] });
			observeDecisions({ allOf: [READ] });
			await waitFor(() => evaluator.instances.length === 2);

			expect(evaluator.instances[0]).to.not.equal(evaluator.instances[1]);
		});
	});

	describe('getPermissionDecision', () => {
		it('waits for the first determined decision', async () => {
			const evaluator = registerEvaluator([READ]);
			let resolved: UmbPermissionDecision | undefined;
			registry.getPermissionDecision(host, { allOf: [READ] }).then((decision) => (resolved = decision));
			await waitFor(() => evaluator.instances.length === 1);
			await new Promise((resolve) => setTimeout(resolve, 20));

			expect(resolved).to.be.undefined;

			evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: true } });
			await waitFor(() => resolved !== undefined);

			expect(resolved).to.deep.equal({ permitted: true, denyReasons: [] });
		});

		it('waits for a pending source', async () => {
			registry.setSource('Test.Source', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [READ] }]);
			registry.setSource('Test.Pending', undefined);
			let resolved: UmbPermissionDecision | undefined;
			registry.getPermissionDecision(host, { allOf: [READ] }).then((decision) => (resolved = decision));
			await new Promise((resolve) => setTimeout(resolve, 20));

			expect(resolved).to.be.undefined;

			registry.setSource('Test.Pending', [{ type: UMB_GLOBAL_PERMISSION_TYPE, allow: [UPDATE] }]);
			await waitFor(() => resolved !== undefined);

			expect(resolved).to.deep.equal({ permitted: true, denyReasons: [] });
		});

		it('destroys its evaluators once it has answered', async () => {
			const evaluator = registerEvaluator([READ]);
			const result = registry.getPermissionDecision(host, { allOf: [READ] });
			await waitFor(() => evaluator.instances.length === 1);
			evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: true } });
			await result;

			expect(evaluator.instances[0].destroyed).to.be.true;
		});

		it('creates separate evaluators for each call', async () => {
			const evaluator = registerEvaluator([READ]);
			registry.getPermissionDecision(host, { allOf: [READ] });
			registry.getPermissionDecision(host, { allOf: [READ] });
			await waitFor(() => evaluator.instances.length === 2);

			expect(evaluator.instances[0]).to.not.equal(evaluator.instances[1]);
		});
	});

	describe('releasing the registry', () => {
		let counting: UmbTestSubscriptionCountingPermissionRegistry;

		beforeEach(() => {
			counting = new UmbTestSubscriptionCountingPermissionRegistry();
			registry = counting;
		});

		function observeOnHost(config: UmbPermissionConfig) {
			const observer = new (class extends UmbControllerBase {})(host);
			observer.observe(registry.permissionDecision(host, config), () => {}, null);
		}

		it('lets go of the registry once nobody observes a permission result', () => {
			const subscription = registry.permissionDecision(host, { allOf: [READ] }).subscribe();

			expect(counting.openSubscriptions).to.be.greaterThan(0);

			subscription.unsubscribe();

			expect(counting.openSubscriptions).to.equal(0);
		});

		it('lets go of the registry once the host of an observed permission result is destroyed', async () => {
			const evaluator = registerEvaluator([READ]);
			observeOnHost({ allOf: [READ] });
			await waitFor(() => evaluator.instances.length === 1);

			expect(counting.openSubscriptions).to.be.greaterThan(0);

			host.destroy();

			expect(counting.openSubscriptions).to.equal(0);
		});

		it('lets go of the registry once getPermissionDecision has answered', async () => {
			const evaluator = registerEvaluator([READ]);
			const result = registry.getPermissionDecision(host, { allOf: [READ] });
			await waitFor(() => evaluator.instances.length === 1);

			expect(counting.openSubscriptions).to.be.greaterThan(0);

			evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: true } });
			await result;

			expect(counting.openSubscriptions).to.equal(0);
		});
	});
});
