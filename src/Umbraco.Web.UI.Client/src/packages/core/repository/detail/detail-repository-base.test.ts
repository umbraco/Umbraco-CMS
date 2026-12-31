import { expect } from 'vitest';
import { UmbDetailRepositoryBase } from './detail-repository-base.js';
import type { UmbDetailDataSource } from './detail-data-source.interface.js';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbContextProviderController, UmbContextToken } from '@umbraco-cms/backoffice/context-api';
import { UmbControllerHostElementMixin, type UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';
import { firstValueFrom } from '@umbraco-cms/backoffice/external/rxjs';
import { UmbObjectState } from '@umbraco-cms/backoffice/observable-api';
import type { UmbDetailStore } from '@umbraco-cms/backoffice/store';

interface UmbTestDetailModel extends UmbEntityModel {
	unique: string;
}

const UMB_TEST_DETAIL_STORE_CONTEXT = new UmbContextToken<UmbDetailStore<UmbTestDetailModel>>('UmbTestDetailStore');

@customElement('umb-test-detail-repository-base-host')
class UmbTestHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

class UmbTestDetailRepository extends UmbDetailRepositoryBase<UmbTestDetailModel> {
	constructor(host: UmbControllerHost) {
		super(
			host,
			class {} as unknown as new (host: UmbControllerHost) => UmbDetailDataSource<UmbTestDetailModel>,
			UMB_TEST_DETAIL_STORE_CONTEXT,
		);
	}
}

describe('UmbDetailRepositoryBase', () => {
	describe('byUnique', () => {
		const model: UmbTestDetailModel = { entityType: 'test', unique: '1' };
		let provider: UmbTestHostElement;
		let host: UmbTestHostElement;
		let repository: UmbTestDetailRepository;

		beforeEach(() => {
			const observable = new UmbObjectState<UmbTestDetailModel | undefined>(model).asObservable();
			provider = new UmbTestHostElement();
			host = new UmbTestHostElement();
			provider.appendChild(host);
			document.body.appendChild(provider);
			new UmbContextProviderController(provider, UMB_TEST_DETAIL_STORE_CONTEXT, {
				byUnique: () => observable,
				getHostElement: () => provider,
			} as unknown as UmbDetailStore<UmbTestDetailModel>);
			repository = new UmbTestDetailRepository(host);
		});

		afterEach(() => {
			provider.remove();
		});

		it('returns the observable of the store', async () => {
			expect(await firstValueFrom(await repository.byUnique('1'))).to.deep.equal(model);
		});

		it('returns an observable without data when the store is gone because the host was detached', async () => {
			await repository.byUnique('1');
			host.remove();
			await Promise.resolve();

			expect(await firstValueFrom(await repository.byUnique('1'))).to.equal(undefined);
		});
	});
});
