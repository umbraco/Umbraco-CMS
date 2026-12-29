import { UMB_MEMBER_SEARCH_PROVIDER_ALIAS } from '../../search/constants.js';
import { manifests as itemRepositoryManifests } from '../../item/repository/manifests.js';
import type { UmbMemberDetailModel } from '../../types.js';
import type { UmbMemberSearchItemModel } from '../../search/types.js';
import type { UmbMemberPickerModalData } from '../member-picker-modal/member-picker-modal.token.js';
import { UmbMemberPickerInputContext } from './input-member.context.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { UmbContextProvider } from '@umbraco-cms/backoffice/context-api';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UMB_MODAL_MANAGER_CONTEXT } from '@umbraco-cms/backoffice/modal';
import { UMB_MEMBER_TYPE_ENTITY_TYPE, type UmbMemberTypeEntityType } from '@umbraco-cms/backoffice/member-type';

@customElement('umb-test-input-member-context-host')
class UmbTestInputMemberContextHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

const member = (memberTypeUnique: string, name = 'Member'): UmbMemberDetailModel =>
	({
		unique: name,
		memberType: { unique: memberTypeUnique },
		variants: [{ name, culture: null }],
	}) as UmbMemberDetailModel;

const searchResult = (memberTypeUnique: string, name = 'Member'): UmbMemberSearchItemModel =>
	({
		unique: name,
		name,
		href: '',
		memberType: { unique: memberTypeUnique },
		variants: [{ name, culture: null }],
	}) as UmbMemberSearchItemModel;

const allowedContentTypes: Array<{ unique: string; entityType: UmbMemberTypeEntityType }> = [
	{ unique: 'allowed-type', entityType: UMB_MEMBER_TYPE_ENTITY_TYPE },
];

describe('UmbMemberPickerInputContext', () => {
	let context: UmbMemberPickerInputContext;
	let openedWith: Array<UmbMemberPickerModalData>;

	beforeAll(() => {
		umbExtensionsRegistry.registerMany(itemRepositoryManifests);
	});

	afterAll(() => {
		umbExtensionsRegistry.unregisterMany(itemRepositoryManifests.map((manifest) => manifest.alias));
	});

	beforeEach(async () => {
		const host = await fixture<UmbTestInputMemberContextHostElement>(
			html`<umb-test-input-member-context-host></umb-test-input-member-context-host>`,
		);

		openedWith = [];
		const modalManager = {
			getHostElement: () => host,
			open: (_host: unknown, _token: unknown, args: { data: UmbMemberPickerModalData }) => {
				openedWith.push(args.data);
				return { onSubmit: () => Promise.reject(new Error('Cancelled')) };
			},
		};
		new UmbContextProvider(
			host,
			UMB_MODAL_MANAGER_CONTEXT,
			modalManager as unknown as typeof UMB_MODAL_MANAGER_CONTEXT.TYPE,
		).hostConnected();

		context = new UmbMemberPickerInputContext(host);
	});

	describe('pickable filter', () => {
		it('only lets members of the allowed member types be picked', async () => {
			await context.openPicker({}, { allowedContentTypes });

			const pickableFilter = openedWith[0].pickableFilter!;
			expect(pickableFilter(member('allowed-type'))).to.be.true;
			expect(pickableFilter(member('other-type'))).to.be.false;
		});

		it('requires both the allowed member types and the given pickable filter to accept a member', async () => {
			await context.openPicker(
				{ pickableFilter: (item) => item.variants[0].name !== 'Rejected' },
				{ allowedContentTypes },
			);

			const pickableFilter = openedWith[0].pickableFilter!;
			expect(pickableFilter(member('allowed-type', 'Accepted'))).to.be.true;
			expect(pickableFilter(member('allowed-type', 'Rejected'))).to.be.false;
			expect(pickableFilter(member('other-type', 'Accepted'))).to.be.false;
		});
	});

	describe('search', () => {
		it('does not search unless a search is asked for, as the member collection has its own filter', async () => {
			await context.openPicker({}, { allowedContentTypes });

			expect(openedWith[0].search?.providerAlias).to.be.undefined;
		});

		it('uses the member search provider when a search is asked for', async () => {
			await context.openPicker({ search: {} });

			expect(openedWith[0].search?.providerAlias).to.equal(UMB_MEMBER_SEARCH_PROVIDER_ALIAS);
		});

		it('uses the member search provider when only a search pickable filter is given', async () => {
			await context.openPicker({ search: { pickableFilter: (item) => item.name !== 'Rejected' } });

			expect(openedWith[0].search?.providerAlias).to.equal(UMB_MEMBER_SEARCH_PROVIDER_ALIAS);
			expect(openedWith[0].search?.pickableFilter?.(searchResult('any-type', 'Rejected'))).to.be.false;
		});

		it('lets members of any member type be picked from the search when the member types are not restricted', async () => {
			await context.openPicker({ search: {} });

			expect(openedWith[0].search?.pickableFilter?.(searchResult('any-type'))).to.be.true;
		});

		it('accepts members without a member type when the member types are not restricted', async () => {
			await context.openPicker({ search: { providerAlias: 'My.SearchProvider' } });

			expect(openedWith[0].pickableFilter!({ unique: 'member' } as UmbMemberDetailModel)).to.be.true;
			expect(openedWith[0].search!.pickableFilter!({ unique: 'member' } as UmbMemberSearchItemModel)).to.be.true;
		});

		it('only lets members of the allowed member types be picked from the search', async () => {
			await context.openPicker({ search: {} }, { allowedContentTypes });

			const pickableFilter = openedWith[0].search!.pickableFilter!;
			expect(pickableFilter(searchResult('allowed-type'))).to.be.true;
			expect(pickableFilter(searchResult('other-type'))).to.be.false;
		});

		it('requires both the allowed member types and the given search pickable filter to accept a search result', async () => {
			await context.openPicker(
				{ search: { pickableFilter: (item) => item.name !== 'Rejected' } },
				{ allowedContentTypes },
			);

			const pickableFilter = openedWith[0].search!.pickableFilter!;
			expect(pickableFilter(searchResult('allowed-type', 'Accepted'))).to.be.true;
			expect(pickableFilter(searchResult('allowed-type', 'Rejected'))).to.be.false;
			expect(pickableFilter(searchResult('other-type', 'Accepted'))).to.be.false;
		});

		it('uses the given search provider', async () => {
			await context.openPicker({ search: { providerAlias: 'My.SearchProvider' } });

			expect(openedWith[0].search?.providerAlias).to.equal('My.SearchProvider');
		});

		it('passes the allowed member types to the search query alongside the given query params', async () => {
			await context.openPicker({ search: { queryParams: { culture: 'en-US' } } }, { allowedContentTypes });

			expect(openedWith[0].search?.queryParams).to.deep.equal({ allowedContentTypes, culture: 'en-US' });
		});
	});
});
