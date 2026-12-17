import type { ManifestPermissionTypeEvaluator } from '../evaluator/permission-type-evaluator.extension.js';
import type { UmbPermission } from '../types.js';
import { UmbPermissionTypeEvaluatorController } from './permission-type-evaluator.controller.js';
import {
	createTestEvaluatorClass,
	UmbTestPermissionHostElement,
	waitFor,
	withoutConsoleError,
} from './permission.test-utils.js';
import { expect } from '@open-wc/testing';

const READ = 'Test.Read';
const UPDATE = 'Test.Update';

describe('UmbPermissionTypeEvaluatorController', () => {
	let host: UmbTestPermissionHostElement;
	let evaluator: ReturnType<typeof createTestEvaluatorClass>;
	let manifest: ManifestPermissionTypeEvaluator;

	beforeEach(() => {
		host = new UmbTestPermissionHostElement();
		evaluator = createTestEvaluatorClass();
		manifest = {
			type: 'permissionTypeEvaluator',
			alias: 'Test.PermissionTypeEvaluator',
			name: 'Test Permission Type Evaluator',
			forPermissionType: 'test-type',
			api: evaluator,
		};
	});

	afterEach(() => {
		host.destroy();
	});

	function createController(
		evaluatorManifest: ManifestPermissionTypeEvaluator,
		verbs: Array<string>,
		permissions: Array<UmbPermission>,
	) {
		const controller = new UmbPermissionTypeEvaluatorController(host, evaluatorManifest, verbs);
		controller.setPermissions(permissions);
		return controller;
	}

	it('creates the evaluator on the controller', async () => {
		const controller = createController(manifest, [READ], []);
		await waitFor(() => evaluator.instances.length === 1);

		expect(controller.hasUmbController(evaluator.instances[0])).to.be.true;
	});

	it('asks the evaluator for the results of the given verbs', async () => {
		createController(manifest, [READ], []);
		await waitFor(() => evaluator.instances[0]?.askedVerbs !== undefined);

		expect(evaluator.instances[0].askedVerbs).to.deep.equal([READ]);
	});

	it('gives the evaluator its permissions before asking for results', async () => {
		const permission = { type: 'test-type', allow: [READ] };
		createController(manifest, [READ], [permission]);
		await waitFor(() => evaluator.instances[0]?.askedVerbs !== undefined);

		expect(evaluator.instances[0].receivedPermissions).to.deep.equal([[permission]]);
		expect(evaluator.instances[0].permissionsWhenAsked).to.deep.equal([permission]);
	});

	it('gives the evaluator the latest permissions set while its class loads', async () => {
		const permission = { type: 'test-type', deny: [READ] };
		const controller = createController(manifest, [READ], [{ type: 'test-type', allow: [READ] }]);
		controller.setPermissions([permission]);
		await waitFor(() => evaluator.instances[0]?.askedVerbs !== undefined);

		expect(evaluator.instances[0].receivedPermissions).to.deep.equal([[permission]]);
		expect(evaluator.instances[0].permissionsWhenAsked).to.deep.equal([permission]);
	});

	it('gives the evaluator permissions set later', async () => {
		const permission = { type: 'test-type', deny: [READ] };
		const controller = createController(manifest, [READ], []);
		await waitFor(() => evaluator.instances.length === 1);
		controller.setPermissions([permission]);

		expect(evaluator.instances[0].receivedPermissions.at(-1)).to.deep.equal([permission]);
	});

	it('holds the results, undefined until the evaluator has answered', async () => {
		const controller = createController(manifest, [READ], []);
		const emitted: Array<unknown> = [];
		controller.results.subscribe((results) => emitted.push(results));
		await waitFor(() => evaluator.instances.length === 1);
		evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: true } });

		expect(emitted).to.deep.equal([undefined, { [READ]: { permitted: true } }]);
	});

	it('holds the results deeply frozen', async () => {
		const controller = createController(manifest, [READ], []);
		let results: Record<string, unknown> | undefined;
		controller.results.subscribe((value) => (results = value));
		await waitFor(() => evaluator.instances.length === 1);
		evaluator.instances[0].resultsState.setValue({ [READ]: { permitted: false, denyReasons: [{ title: 'No' }] } });

		expect(Object.isFrozen(results)).to.be.true;
		expect(Object.isFrozen(results?.[READ])).to.be.true;
	});

	it('destroys the evaluator with the controller', async () => {
		const controller = createController(manifest, [READ], []);
		await waitFor(() => evaluator.instances.length === 1);
		controller.destroy();

		expect(evaluator.instances[0].destroyed).to.be.true;
	});

	it('does not create the evaluator when the controller is destroyed before its class has loaded', async () => {
		const rejections: Array<unknown> = [];
		const onRejection = (event: PromiseRejectionEvent) => {
			rejections.push(event.reason);
			event.preventDefault();
		};
		window.addEventListener('unhandledrejection', onRejection);

		try {
			let resolveApi: () => void = () => {};
			const slowManifest: ManifestPermissionTypeEvaluator = {
				...manifest,
				api: () => new Promise((resolve) => (resolveApi = () => resolve({ default: evaluator }))),
			};
			const controller = createController(slowManifest, [READ], []);
			controller.destroy();
			resolveApi();
			await new Promise((resolve) => setTimeout(resolve, 20));
		} finally {
			window.removeEventListener('unhandledrejection', onRejection);
		}

		expect(evaluator.instances).to.deep.equal([]);
		expect(rejections).to.deep.equal([]);
	});

	it('denies the given verbs when the evaluator cannot be created', async () => {
		const brokenManifest: ManifestPermissionTypeEvaluator = {
			...manifest,
			api: () => Promise.reject(new Error('Not found')),
		};

		await withoutConsoleError(async () => {
			const controller = createController(brokenManifest, [READ, UPDATE], []);
			let results: unknown;
			controller.results.subscribe((value) => (results = value));
			await waitFor(() => results !== undefined);

			expect(results).to.deep.equal({ [READ]: { permitted: false }, [UPDATE]: { permitted: false } });
		});
	});

	describe('loading the evaluator class', () => {
		function countingManifest(load: () => Promise<unknown>) {
			const counted = { calls: 0 };
			const countedManifest = {
				...manifest,
				api: () => {
					counted.calls++;
					return load();
				},
			} as ManifestPermissionTypeEvaluator;
			return { counted, countedManifest };
		}

		it('loads the class once for evaluators created while it loads', async () => {
			const { counted, countedManifest } = countingManifest(() => Promise.resolve({ api: evaluator }));
			createController(countedManifest, [READ], []);
			createController(countedManifest, [READ], []);
			createController(countedManifest, [READ], []);
			await waitFor(() => evaluator.instances.length === 3);

			expect(counted.calls).to.equal(1);
		});

		it('creates later evaluators without waiting, with their permissions before their results', async () => {
			const { counted, countedManifest } = countingManifest(() => Promise.resolve({ api: evaluator }));
			createController(countedManifest, [READ], []);
			await waitFor(() => evaluator.instances.length === 1);

			const permission = { type: 'test-type', allow: [READ] };
			createController(countedManifest, [UPDATE], [permission]);

			expect(evaluator.instances[1]?.askedVerbs).to.deep.equal([UPDATE]);
			expect(evaluator.instances[1]?.permissionsWhenAsked).to.deep.equal([permission]);
			expect(counted.calls).to.equal(1);
		});

		it('creates the evaluator only once its permissions are set', async () => {
			createController(manifest, [READ], []);
			await waitFor(() => evaluator.instances.length === 1);

			const permission = { type: 'test-type', allow: [READ] };
			const controller = new UmbPermissionTypeEvaluatorController(host, manifest, [READ]);
			await new Promise((resolve) => setTimeout(resolve, 20));
			expect(evaluator.instances.length).to.equal(1);

			controller.setPermissions([permission]);
			expect(evaluator.instances.length).to.equal(2);
			expect(evaluator.instances[1].receivedPermissions).to.deep.equal([[permission]]);
			expect(evaluator.instances[1].permissionsWhenAsked).to.deep.equal([permission]);
		});

		it('waits for its permissions when the class loads before they are set', async () => {
			const loaded = countingManifest(() => Promise.resolve({ api: evaluator }));
			const controller = new UmbPermissionTypeEvaluatorController(host, loaded.countedManifest, [READ]);
			await waitFor(() => loaded.counted.calls === 1);
			await new Promise((resolve) => setTimeout(resolve, 20));
			expect(evaluator.instances.length).to.equal(0);

			const permission = { type: 'test-type', allow: [READ] };
			controller.setPermissions([permission]);
			expect(evaluator.instances.length).to.equal(1);
			expect(evaluator.instances[0].receivedPermissions).to.deep.equal([[permission]]);
			expect(evaluator.instances[0].permissionsWhenAsked).to.deep.equal([permission]);
		});

		it('tries again for the next evaluator when loading fails', async () => {
			let fail = true;
			const { counted, countedManifest } = countingManifest(() =>
				fail ? Promise.reject(new Error('Offline')) : Promise.resolve({ api: evaluator }),
			);

			await withoutConsoleError(async () => {
				const failed = createController(countedManifest, [READ], []);
				let results: unknown;
				failed.results.subscribe((value) => (results = value));
				await waitFor(() => results !== undefined);
			});
			fail = false;
			createController(countedManifest, [READ], []);
			await waitFor(() => evaluator.instances.length === 1);

			expect(counted.calls).to.equal(2);
		});

		it('loads the class again for a manifest registered anew', async () => {
			const first = countingManifest(() => Promise.resolve({ api: evaluator }));
			createController(first.countedManifest, [READ], []);
			await waitFor(() => evaluator.instances.length === 1);

			const replacement = createTestEvaluatorClass();
			const second = countingManifest(() => Promise.resolve({ api: replacement }));
			createController(second.countedManifest, [READ], []);
			await waitFor(() => replacement.instances.length === 1);

			expect(second.counted.calls).to.equal(1);
		});
	});
});
