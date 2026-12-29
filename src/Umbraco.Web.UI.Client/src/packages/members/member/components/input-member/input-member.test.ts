import { UMB_MEMBER_SEARCH_PROVIDER_ALIAS } from '../../search/constants.js';
import { manifests as itemRepositoryManifests } from '../../item/repository/manifests.js';
import type { UmbMemberDetailModel } from '../../types.js';
import type { UmbMemberSearchItemModel } from '../../search/types.js';
import type { UmbMemberPickerModalData } from '../member-picker-modal/member-picker-modal.token.js';
import { UmbInputMemberElement } from './input-member.element.js';
import { UMB_MEMBER_ITEM_REPOSITORY_ALIAS } from '../../item/repository/manifests.js';
import { expect } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import {
	type UmbTestRunnerWindow,
	defaultA11yConfig,
	provideTestModalManager,
	registerTestItemRepository,
} from '@umbraco-cms/internal/test-utils';
import { UmbContextProvider } from '@umbraco-cms/backoffice/context-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UMB_MODAL_MANAGER_CONTEXT } from '@umbraco-cms/backoffice/modal';

const browseRow = (name: string, memberTypeUnique = 'member-type'): UmbMemberDetailModel =>
	({
		unique: name,
		memberType: { unique: memberTypeUnique },
		variants: [{ name, culture: null }],
	}) as UmbMemberDetailModel;

const searchResult = (name: string, memberTypeUnique = 'member-type'): UmbMemberSearchItemModel =>
	({
		unique: name,
		name,
		href: '',
		memberType: { unique: memberTypeUnique },
		variants: [{ name, culture: null }],
	}) as UmbMemberSearchItemModel;

describe('UmbInputMemberElement', () => {
	let element: UmbInputMemberElement;
	let openedWith: Array<UmbMemberPickerModalData>;

	const openPicker = async () => {
		element.shadowRoot!.querySelector<HTMLElement>('#btn-add')!.click();
		await waitUntil(() => openedWith.length === 1, 'the picker modal was opened');
		return openedWith[0];
	};

	beforeAll(() => {
		umbExtensionsRegistry.registerMany(itemRepositoryManifests);
	});

	afterAll(() => {
		umbExtensionsRegistry.unregisterMany(itemRepositoryManifests.map((manifest) => manifest.alias));
	});

	beforeEach(async () => {
		const host = await fixture<HTMLElement>(html`<div><umb-input-member></umb-input-member></div>`);
		element = host.querySelector<UmbInputMemberElement>('umb-input-member')!;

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
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbInputMemberElement);
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await expect(element).shadowDom.to.be.accessible(defaultA11yConfig);
		});
	}

	describe('pickable filters', () => {
		it('prevents members rejected by the browse pickable filter from being picked', async () => {
			element.browsePickableFilter = (item) => item.variants[0].name !== 'Rejected';

			const { pickableFilter } = await openPicker();

			expect(pickableFilter!(browseRow('Accepted'))).to.be.true;
			expect(pickableFilter!(browseRow('Rejected'))).to.be.false;
		});

		it('prevents members rejected by the search pickable filter from being picked from the member search', async () => {
			element.searchPickableFilter = (item) => item.name !== 'Rejected';

			const { search } = await openPicker();

			expect(search?.providerAlias).to.equal(UMB_MEMBER_SEARCH_PROVIDER_ALIAS);
			expect(search!.pickableFilter!(searchResult('Accepted'))).to.be.true;
			expect(search!.pickableFilter!(searchResult('Rejected'))).to.be.false;
		});

		it('only lets members of the allowed member types be picked, when browsing and when searching', async () => {
			element.allowedContentTypeIds = ['allowed-type'];

			const { pickableFilter, search } = await openPicker();

			expect(pickableFilter!(browseRow('Member', 'allowed-type'))).to.be.true;
			expect(pickableFilter!(browseRow('Member', 'other-type'))).to.be.false;
			expect(search!.pickableFilter!(searchResult('Member', 'allowed-type'))).to.be.true;
			expect(search!.pickableFilter!(searchResult('Member', 'other-type'))).to.be.false;
		});

		it('passes the deprecated filter to the picker', async () => {
			const filter = () => true;
			// eslint-disable-next-line @typescript-eslint/no-deprecated
			element.filter = filter;

			// eslint-disable-next-line @typescript-eslint/no-deprecated
			expect((await openPicker()).filter).to.equal(filter);
		});

		it('does not pass a filter to the picker when none is set', async () => {
			// eslint-disable-next-line @typescript-eslint/no-deprecated
			expect((await openPicker()).filter).to.be.undefined;
		});
	});
});

describe('UmbInputMemberElement', () => {
	describe('replace action', () => {
		let unregisterRepository: () => void;

		beforeAll(() => {
			unregisterRepository = registerTestItemRepository(UMB_MEMBER_ITEM_REPOSITORY_ALIAS, (unique) => ({
				unique,
				entityType: 'member',
				name: `Item ${unique}`,
				icon: 'icon-document',
			}));
		});

		afterAll(() => unregisterRepository());

		const setup = async (max: number) => {
			const host = await fixture<HTMLElement>(html`<div></div>`);
			const opened = provideTestModalManager(host, { selection: ['b'] });
			const input = document.createElement('umb-input-member');
			input.max = max;
			input.selection = ['a'];
			host.appendChild(input);
			await waitUntil(() => input.shadowRoot?.querySelector('uui-action-bar'), 'the picked item was not rendered');
			return { input, opened };
		};

		const replaceButton = (input: UmbInputMemberElement) =>
			input.shadowRoot!.querySelector<HTMLElement>(
				`uui-action-bar uui-button[label="${input.localize.term('actions_replace')}"]`,
			);

		it('replaces the only item with the one picked, when a single item is allowed', async () => {
			const { input, opened } = await setup(1);
			expect(replaceButton(input), 'replace button').to.exist;

			replaceButton(input)!.click();
			await waitUntil(() => input.selection[0] === 'b', 'the item was not changed');

			expect(opened).to.have.lengthOf(1);
			expect(input.selection).to.deep.equal(['b']);
		});

		it('does not offer replace when more than one item is allowed', async () => {
			const { input } = await setup(2);
			expect(replaceButton(input)).to.be.null;
		});
	});
});
