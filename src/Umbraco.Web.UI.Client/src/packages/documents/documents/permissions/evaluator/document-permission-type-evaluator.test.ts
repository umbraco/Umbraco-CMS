import {
	UMB_DOCUMENT_PERMISSION_CREATE,
	UMB_DOCUMENT_PERMISSION_DELETE,
	UMB_DOCUMENT_PERMISSION_READ,
	UMB_DOCUMENT_PERMISSION_TYPE,
	UMB_DOCUMENT_PERMISSION_UPDATE,
} from '../constants.js';
import { UmbTestDocumentPermissionHostElement } from '../document-permission.test-utils.js';
import type { UmbDocumentPermissionMeta } from '../types.js';
import { UMB_DOCUMENT_ROOT_ENTITY_TYPE } from '../../entity.js';
import { UMB_DOCUMENT_RECYCLE_BIN_ROOT_ENTITY_TYPE } from '../../recycle-bin/root/entity.js';
import { UmbDocumentPermissionTypeEvaluator } from './document-permission-type-evaluator.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import type { UmbPermission, UmbPermissionTypeEvaluatorResult } from '@umbraco-cms/backoffice/permission';

const READ = UMB_DOCUMENT_PERMISSION_READ;
const CREATE = UMB_DOCUMENT_PERMISSION_CREATE;
const UPDATE = UMB_DOCUMENT_PERMISSION_UPDATE;
const DELETE = UMB_DOCUMENT_PERMISSION_DELETE;
const ALL = [READ, CREATE, UPDATE, DELETE];
const LOCKED = { title: 'Locked' };
const ARCHIVED = { title: 'Archived' };

type Results = Record<string, UmbPermissionTypeEvaluatorResult> | undefined;

function defaults(...allow: Array<string>): UmbPermission<UmbDocumentPermissionMeta> {
	return { type: UMB_DOCUMENT_PERMISSION_TYPE, allow };
}

function onDocument(unique: string, permission: Omit<UmbPermission<UmbDocumentPermissionMeta>, 'type' | 'meta'>) {
	return { type: UMB_DOCUMENT_PERMISSION_TYPE, meta: { document: { unique } }, ...permission };
}

function denyEverywhere(verb: string, denyReason?: { title: string }): UmbPermission<UmbDocumentPermissionMeta> {
	return { type: UMB_DOCUMENT_PERMISSION_TYPE, deny: [verb], denyReason };
}

describe('UmbDocumentPermissionTypeEvaluator', () => {
	let host: UmbTestDocumentPermissionHostElement;
	let evaluator: UmbDocumentPermissionTypeEvaluator;
	let latest: Results;
	let emissions: number;

	beforeEach(() => {
		host = new UmbTestDocumentPermissionHostElement().withEntityContext();
		document.body.appendChild(host);
		host.setUser({});
	});

	afterEach(() => {
		evaluator?.destroy();
		document.body.innerHTML = '';
	});

	async function evaluate(verbs: Array<string>, permissions: Array<UmbPermission<UmbDocumentPermissionMeta>>) {
		evaluator = new UmbDocumentPermissionTypeEvaluator(host);
		evaluator.setPermissions(permissions);
		emissions = 0;
		evaluator.results(verbs).subscribe((results) => {
			emissions++;
			latest = results;
		});
		await aTimeout(0);
		return latest;
	}

	async function permitted(verb: string, permissions: Array<UmbPermission<UmbDocumentPermissionMeta>>) {
		return (await evaluate([verb], permissions))?.[verb]?.permitted;
	}

	describe('allows', () => {
		it('permits a verb of the defaults', async () => {
			host.setDocument('document');
			expect(await permitted(READ, [defaults(READ)])).to.be.true;
		});

		it('denies a verb nobody allows', async () => {
			host.setDocument('document');
			expect(await evaluate([DELETE], [defaults(READ)])).to.deep.equal({ [DELETE]: { permitted: false } });
		});

		it('denies without permissions', async () => {
			host.setDocument('document');
			expect(await permitted(READ, [])).to.be.false;
		});

		it("denies a verb the document's own permission leaves out, even when the defaults allow it", async () => {
			host.setDocument('restricted');
			expect(await permitted(DELETE, [defaults(...ALL), onDocument('restricted', { allow: [READ] })])).to.be.false;
		});

		it("applies a document's permission instead of the defaults to its descendants", async () => {
			host.setDocument('grandchild', ['restricted', 'child']);
			expect(await permitted(DELETE, [defaults(...ALL), onDocument('restricted', { allow: [READ] })])).to.be.false;
		});

		it("does not apply a document's permission outside its descendants", async () => {
			host.setDocument('sibling', ['parent']);
			expect(await permitted(DELETE, [defaults(...ALL), onDocument('restricted', { allow: [READ] })])).to.be.true;
		});

		it("replaces the defaults with a document's permission that allows no verbs", async () => {
			host.setDocument('restricted');
			expect(await permitted(READ, [defaults(...ALL), onDocument('restricted', { allow: [] })])).to.be.false;
		});

		it("grants verbs of a document's permission that the defaults lack", async () => {
			host.setDocument('granted');
			expect(await permitted(DELETE, [defaults(READ), onDocument('granted', { allow: [READ, DELETE] })])).to.be.true;
		});

		it('uses the nearest permission when it allows more', async () => {
			host.setDocument('document', ['outer', 'inner']);
			const permissions = [
				defaults(READ),
				onDocument('outer', { allow: [READ] }),
				onDocument('inner', { allow: [READ, DELETE] }),
			];
			expect(await permitted(DELETE, permissions)).to.be.true;
		});

		it('uses the nearest permission when it allows less', async () => {
			host.setDocument('document', ['outer', 'inner']);
			const permissions = [
				defaults(...ALL),
				onDocument('outer', { allow: [READ, DELETE] }),
				onDocument('inner', { allow: [READ] }),
			];
			expect(await permitted(DELETE, permissions)).to.be.false;
		});

		it('combines the allows of permissions on the same document', async () => {
			host.setDocument('document');
			const permissions = [onDocument('document', { allow: [READ] }), onDocument('document', { allow: [DELETE] })];
			expect(await evaluate([READ, DELETE], permissions)).to.deep.equal({
				[READ]: { permitted: true },
				[DELETE]: { permitted: true },
			});
		});

		it("does not replace the defaults with a document's permission that only denies", async () => {
			host.setDocument('document');
			expect(await permitted(READ, [defaults(READ), onDocument('document', { deny: [DELETE] })])).to.be.true;
		});
	});

	describe('denies', () => {
		it('denies a verb denied without a document, with the reason', async () => {
			host.setDocument('document');
			expect(await evaluate([READ], [defaults(READ), denyEverywhere(READ, LOCKED)])).to.deep.equal({
				[READ]: { permitted: false, denyReasons: [LOCKED] },
			});
		});

		it('denies a verb denied on the document', async () => {
			host.setDocument('document');
			const results = await evaluate(
				[READ],
				[defaults(READ), onDocument('document', { deny: [READ], denyReason: LOCKED })],
			);
			expect(results).to.deep.equal({ [READ]: { permitted: false, denyReasons: [LOCKED] } });
		});

		it('denies a verb denied on an ancestor', async () => {
			host.setDocument('document', ['ancestor']);
			expect(await permitted(READ, [defaults(READ), onDocument('ancestor', { deny: [READ] })])).to.be.false;
		});

		it('does not deny a verb denied on another document', async () => {
			host.setDocument('document', ['ancestor']);
			expect(await permitted(READ, [defaults(READ), onDocument('other', { deny: [READ] })])).to.be.true;
		});

		it('does not deny other verbs', async () => {
			host.setDocument('document');
			expect(await permitted(UPDATE, [defaults(READ, UPDATE), denyEverywhere(READ)])).to.be.true;
		});

		it('denies over an allow on the same document', async () => {
			host.setDocument('document');
			expect(await permitted(READ, [onDocument('document', { allow: [READ], deny: [READ] })])).to.be.false;
		});

		it('gives the reasons of every denying permission, and none for a deny without a reason', async () => {
			host.setDocument('document', ['ancestor']);
			const permissions = [
				defaults(READ),
				denyEverywhere(READ, LOCKED),
				onDocument('ancestor', { deny: [READ], denyReason: ARCHIVED }),
				denyEverywhere(READ),
			];
			expect((await evaluate([READ], permissions))?.[READ]).to.deep.equal({
				permitted: false,
				denyReasons: [LOCKED, ARCHIVED],
			});
		});
	});

	describe('start nodes', () => {
		it('permits inside the start nodes', async () => {
			host.setUser({ hasDocumentRootAccess: false, documentStartNodeUniques: ['start'] });
			host.setDocument('document', ['start']);
			expect(await permitted(READ, [defaults(READ)])).to.be.true;
		});

		it('permits the start node itself', async () => {
			host.setUser({ hasDocumentRootAccess: false, documentStartNodeUniques: ['start'] });
			host.setDocument('start');
			expect(await permitted(READ, [defaults(READ)])).to.be.true;
		});

		it('denies outside the start nodes', async () => {
			host.setUser({ hasDocumentRootAccess: false, documentStartNodeUniques: ['start'] });
			host.setDocument('document', ['elsewhere']);
			expect(await permitted(READ, [defaults(READ), onDocument('document', { allow: [READ] })])).to.be.false;
		});

		it('denies without start nodes or root access', async () => {
			host.setUser({ hasDocumentRootAccess: false });
			host.setDocument('document');
			expect(await permitted(READ, [defaults(READ)])).to.be.false;
		});
	});

	describe('roots', () => {
		for (const entityType of [UMB_DOCUMENT_ROOT_ENTITY_TYPE, UMB_DOCUMENT_RECYCLE_BIN_ROOT_ENTITY_TYPE]) {
			describe(entityType, () => {
				it('uses the defaults with root access', async () => {
					host.setEntity(entityType, null);
					const permissions = [defaults(CREATE), onDocument('document', { allow: [] })];
					expect(await evaluate([CREATE, DELETE], permissions)).to.deep.equal({
						[CREATE]: { permitted: true },
						[DELETE]: { permitted: false },
					});
				});

				it('denies without root access', async () => {
					host.setUser({ hasDocumentRootAccess: false, documentStartNodeUniques: ['start'] });
					host.setEntity(entityType, null);
					expect(await permitted(CREATE, [defaults(CREATE)])).to.be.false;
				});

				it('applies a deny without a document', async () => {
					host.setEntity(entityType, null);
					expect(await permitted(CREATE, [defaults(CREATE), denyEverywhere(CREATE)])).to.be.false;
				});
			});
		}
	});

	describe('entity', () => {
		it('answers undefined until the entity is known', async () => {
			expect(await evaluate([READ], [defaults(READ)])).to.be.undefined;

			host.setDocument('document');

			expect(latest).to.deep.equal({ [READ]: { permitted: true } });
		});

		it('answers undefined until the current user is known', async () => {
			const withoutUser = new UmbTestDocumentPermissionHostElement().withEntityContext();
			document.body.appendChild(withoutUser);
			withoutUser.setDocument('document');
			host = withoutUser;

			expect(await evaluate([READ], [defaults(READ)])).to.be.undefined;

			host.setUser({});

			expect(latest).to.deep.equal({ [READ]: { permitted: true } });
		});

		it('denies outside a document entity', async () => {
			host.setEntity('media', 'media-item');
			expect(await evaluate([READ], [defaults(READ)])).to.deep.equal({ [READ]: { permitted: false } });
		});

		it('denies without an entity context', async () => {
			host = new UmbTestDocumentPermissionHostElement();
			document.body.appendChild(host);
			host.setUser({});

			await evaluate([READ], [defaults(READ)]);
			await new Promise((resolve) => requestAnimationFrame(() => setTimeout(resolve)));

			expect(latest).to.deep.equal({ [READ]: { permitted: false } });
		});
	});

	describe('changes', () => {
		it('answers only the asked verbs', async () => {
			host.setDocument('document');
			expect(Object.keys((await evaluate([READ], [defaults(...ALL)])) ?? {})).to.deep.equal([READ]);
		});

		it('updates when the permissions change', async () => {
			host.setDocument('document');
			await evaluate([DELETE], [defaults(READ)]);

			evaluator.setPermissions([defaults(READ, DELETE)]);

			expect(latest?.[DELETE]).to.deep.equal({ permitted: true });
		});

		it('updates when the entity changes', async () => {
			host.setDocument('restricted');
			await evaluate([DELETE], [defaults(DELETE), onDocument('restricted', { allow: [] })]);

			host.setDocument('other');

			expect(latest?.[DELETE]).to.deep.equal({ permitted: true });
		});

		it('updates when the ancestors change', async () => {
			host.setDocument('document');
			await evaluate([DELETE], [defaults(DELETE), onDocument('restricted', { allow: [] })]);

			host.setDocument('document', ['restricted']);

			expect(latest?.[DELETE]).to.deep.equal({ permitted: false });
		});

		it('updates when the start nodes change', async () => {
			host.setDocument('document');
			await evaluate([READ], [defaults(READ)]);

			host.setUser({ hasDocumentRootAccess: false });

			expect(latest?.[READ]).to.deep.equal({ permitted: false });
		});

		it('does not answer again when nothing it reads changed', async () => {
			host.setDocument('document');
			await evaluate([READ], [defaults(READ)]);
			const before = emissions;

			evaluator.setPermissions([defaults(READ)]);

			expect(emissions).to.equal(before);
		});
	});

	it('does not fail when destroyed before it knows there is no entity context', async () => {
		host = new UmbTestDocumentPermissionHostElement();
		document.body.appendChild(host);
		const errors: Array<unknown> = [];
		const onRejection = (event: PromiseRejectionEvent) => errors.push(event.reason);
		window.addEventListener('unhandledrejection', onRejection);

		evaluator = new UmbDocumentPermissionTypeEvaluator(host);
		evaluator.destroy();
		await new Promise((resolve) => requestAnimationFrame(() => setTimeout(resolve)));
		window.removeEventListener('unhandledrejection', onRejection);

		expect(errors).to.be.empty;
	});
});
