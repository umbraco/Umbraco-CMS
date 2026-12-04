import { UmbDetailRepositoryBase } from './detail-repository-base.js';
import type { UmbDetailDataSource } from './detail-data-source.interface.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UmbDetailStoreBase } from '@umbraco-cms/backoffice/store';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';

const TEST_STORE_ALIAS = 'UmbTestDetailStore';
const CANONICAL_UNIQUE = '1f387624-fbe5-49e0-9192-36eef6ecc370';
const ALTERNATIVE_UNIQUE = '1f387624fbe549e0919236eef6ecc370';

interface UmbTestDetailModel extends UmbEntityModel {
	unique: string;
	name: string;
}

@customElement('umb-test-detail-repository-host')
class UmbTestDetailRepositoryHostElement extends UmbElementMixin(HTMLElement) {}

class UmbTestDetailStore extends UmbDetailStoreBase<UmbTestDetailModel> {
	constructor(host: UmbControllerHost) {
		super(host, TEST_STORE_ALIAS);
	}
}

class UmbTestDetailDataSource implements UmbDetailDataSource<UmbTestDetailModel> {
	constructor(_host: UmbControllerHost) {}

	async createScaffold() {
		return { data: { entityType: 'umb-test-entity', unique: CANONICAL_UNIQUE, name: '' } };
	}

	async read() {
		return { data: { entityType: 'umb-test-entity', unique: CANONICAL_UNIQUE, name: 'Test entity' } };
	}

	async create(data: UmbTestDetailModel) {
		return { data };
	}

	async update(data: UmbTestDetailModel) {
		return { data };
	}

	async delete() {
		return {};
	}
}

class UmbTestDetailRepository extends UmbDetailRepositoryBase<UmbTestDetailModel> {
	constructor(host: UmbControllerHost) {
		super(host, UmbTestDetailDataSource, TEST_STORE_ALIAS);
	}
}

describe('UmbDetailRepositoryBase', () => {
	let repository: UmbTestDetailRepository;

	beforeEach(() => {
		const host = new UmbTestDetailRepositoryHostElement();
		document.body.appendChild(host);
		new UmbTestDetailStore(host);
		repository = new UmbTestDetailRepository(host);
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	describe('requestByUnique', () => {
		it('observes the entity by the unique the data source returns, when it was requested by another form of that unique', async () => {
			const { asObservable } = await repository.requestByUnique(ALTERNATIVE_UNIQUE);

			let observed: UmbTestDetailModel | undefined;
			const subscription = asObservable?.()?.subscribe((value) => (observed = value));
			subscription?.unsubscribe();

			expect(observed?.unique).to.equal(CANONICAL_UNIQUE);
		});
	});
});
