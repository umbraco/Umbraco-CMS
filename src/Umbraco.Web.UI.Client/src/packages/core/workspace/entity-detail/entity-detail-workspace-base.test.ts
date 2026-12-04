import { UmbEntityDetailWorkspaceContextBase } from './entity-detail-workspace-base.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UmbDetailRepositoryBase, type UmbDetailDataSource } from '@umbraco-cms/backoffice/repository';
import { UmbDetailStoreBase } from '@umbraco-cms/backoffice/store';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';

const TEST_ENTITY_TYPE = 'umb-test-entity-detail';
const TEST_REPOSITORY_ALIAS = 'Umb.Test.Repository.EntityDetail';
const TEST_STORE_ALIAS = 'UmbTestEntityDetailStore';
const CANONICAL_UNIQUE = '1f387624-fbe5-49e0-9192-36eef6ecc370';
const ALTERNATIVE_UNIQUE = '1f387624fbe549e0919236eef6ecc370';

interface UmbTestEntityDetailModel extends UmbEntityModel {
	unique: string;
	name: string;
}

@customElement('umb-test-entity-detail-workspace-host')
class UmbTestEntityDetailWorkspaceHostElement extends UmbElementMixin(HTMLElement) {}

class UmbTestEntityDetailStore extends UmbDetailStoreBase<UmbTestEntityDetailModel> {
	constructor(host: UmbControllerHost) {
		super(host, TEST_STORE_ALIAS);
	}
}

class UmbTestEntityDetailDataSource implements UmbDetailDataSource<UmbTestEntityDetailModel> {
	constructor(_host: UmbControllerHost) {}

	async createScaffold() {
		return { data: { entityType: TEST_ENTITY_TYPE, unique: CANONICAL_UNIQUE, name: '' } };
	}

	async read() {
		return { data: { entityType: TEST_ENTITY_TYPE, unique: CANONICAL_UNIQUE, name: 'Test entity' } };
	}

	async create(data: UmbTestEntityDetailModel) {
		return { data };
	}

	async update(data: UmbTestEntityDetailModel) {
		return { data };
	}

	async delete() {
		return {};
	}
}

class UmbTestEntityDetailRepository extends UmbDetailRepositoryBase<UmbTestEntityDetailModel> {
	constructor(host: UmbControllerHost) {
		super(host, UmbTestEntityDetailDataSource, TEST_STORE_ALIAS);
	}
}

class UmbTestEntityDetailWorkspaceContext extends UmbEntityDetailWorkspaceContextBase<UmbTestEntityDetailModel> {
	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: 'Umb.Test.Workspace.EntityDetail',
			entityType: TEST_ENTITY_TYPE,
			detailRepositoryAlias: TEST_REPOSITORY_ALIAS,
		});
	}
}

describe('UmbEntityDetailWorkspaceContextBase', () => {
	let context: UmbTestEntityDetailWorkspaceContext;
	let originalUrl: string;

	before(() => {
		umbExtensionsRegistry.register({
			type: 'repository',
			alias: TEST_REPOSITORY_ALIAS,
			name: 'Test Entity Detail Repository',
			api: UmbTestEntityDetailRepository,
		});
	});

	after(() => {
		umbExtensionsRegistry.unregister(TEST_REPOSITORY_ALIAS);
	});

	beforeEach(() => {
		originalUrl = window.location.href;
		const host = new UmbTestEntityDetailWorkspaceHostElement();
		document.body.appendChild(host);
		new UmbTestEntityDetailStore(host);
		context = new UmbTestEntityDetailWorkspaceContext(host);
	});

	afterEach(() => {
		context.destroy();
		document.body.innerHTML = '';
		window.history.replaceState(null, '', originalUrl);
	});

	describe('load', () => {
		it('uses the unique returned by the repository when the entity was requested by another form of that unique', async () => {
			await context.load(ALTERNATIVE_UNIQUE);

			expect(context.getUnique()).to.equal(CANONICAL_UNIQUE);
		});

		it('keeps the loaded data when the entity was requested by another form of its unique', async () => {
			await context.load(ALTERNATIVE_UNIQUE);

			expect(context.getData()?.name).to.equal('Test entity');
		});

		it('replaces the requested unique in the URL with the unique returned by the repository', async () => {
			window.history.replaceState(
				null,
				'',
				`/section/test/workspace/${TEST_ENTITY_TYPE}/edit/${ALTERNATIVE_UNIQUE}/view/info`,
			);

			await context.load(ALTERNATIVE_UNIQUE);

			expect(window.location.pathname).to.equal(
				`/section/test/workspace/${TEST_ENTITY_TYPE}/edit/${CANONICAL_UNIQUE}/view/info`,
			);
		});

		it('leaves the URL unchanged when the entity was requested by the unique the repository returns', async () => {
			const path = `/section/test/workspace/${TEST_ENTITY_TYPE}/edit/${CANONICAL_UNIQUE}/view/info`;
			window.history.replaceState(null, '', path);

			await context.load(CANONICAL_UNIQUE);

			expect(window.location.pathname).to.equal(path);
		});
	});
});
