import './member-table-collection-view.element.js';
import type { UmbMemberTableCollectionViewElement } from './member-table-collection-view.element.js';
import type { UmbMemberCollectionModel } from '../../types.js';
import { UmbMemberTypeItemStore } from '../../../../member-type/repository/item/member-type-item.store.js';
import { UmbTableDeselectedEvent, UmbTableSelectedEvent } from '@umbraco-cms/backoffice/components';
import type { UmbTableElement } from '@umbraco-cms/backoffice/components';
import { UmbDefaultCollectionContext } from '@umbraco-cms/backoffice/collection';
import type { UmbCollectionConfiguration } from '@umbraco-cms/backoffice/collection';
import { expect } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';

@customElement('test-member-table-collection-host')
class UmbTestMemberTableCollectionHostElement extends UmbElementMixin(HTMLElement) {
	collectionContext = new UmbDefaultCollectionContext(this, '');

	constructor() {
		super();
		new UmbMemberTypeItemStore(this);
	}
}

const member = (unique: string): UmbMemberCollectionModel =>
	({
		unique,
		entityType: 'member',
		username: `member-${unique}`,
		email: `member-${unique}@example.test`,
		kind: 'Default',
		groups: [],
		memberType: { unique: 'member-type-1-id', icon: '' },
		variants: [{ name: `Member ${unique}`, culture: null }],
	}) as unknown as UmbMemberCollectionModel;

describe('UmbMemberTableCollectionViewElement', () => {
	let host: UmbTestMemberTableCollectionHostElement;
	let element: UmbMemberTableCollectionViewElement;

	const render = async (config: UmbCollectionConfiguration) => {
		host = await fixture(html`
			<test-member-table-collection-host>
				<umb-member-table-collection-view></umb-member-table-collection-view>
			</test-member-table-collection-host>
		`);
		host.collectionContext.setConfig(config);
		element = host.querySelector('umb-member-table-collection-view')!;
		// Sets the items directly on the context, as the view only reads them.
		host.collectionContext['_items'].setValue([member('1'), member('2')]);
		await waitUntil(() => getTable()?.items.length === 2, 'The members were never rendered');
	};

	const getTable = (): UmbTableElement | null | undefined => element?.shadowRoot?.querySelector('umb-table');
	const columnAliases = () => getTable()!.columns.map((column) => column.alias);
	const nameHasLink = () => !!getTable()!.shadowRoot?.querySelector('a[href*="member/edit"]');

	describe('in a collection without selection', () => {
		// A section collection is configured without a selection configuration.
		beforeEach(() => render({}));

		it('does not allow selecting members', () => {
			expect(getTable()!.config.allowSelection).to.be.false;
		});

		it('links each member to its workspace and offers its actions', async () => {
			await getTable()!.updateComplete;
			expect(nameHasLink()).to.be.true;
			expect(columnAliases()).to.include('entityActions');
		});
	});

	describe('in a picker', () => {
		beforeEach(() =>
			render({
				hideItemActions: true,
				selectionConfiguration: {
					selectable: true,
					multiple: true,
					selectOnly: true,
					selectableFilter: (item) => item.unique !== '2',
				},
			}),
		);

		it('allows selecting members', () => {
			expect(getTable()!.config.allowSelection).to.be.true;
		});

		it('only lets the selectable filter pass members be selected', () => {
			expect(getTable()!.items.map((item) => item.selectable)).to.deep.equal([true, false]);
		});

		it('shows names without links and without item actions', async () => {
			await getTable()!.updateComplete;
			expect(nameHasLink()).to.be.false;
			expect(columnAliases()).to.not.include('entityActions');
		});

		it('selects a member in the collection when its row is selected', () => {
			getTable()!.dispatchEvent(new UmbTableSelectedEvent({ itemId: '1' }));

			expect(host.collectionContext.selection.getSelection()).to.deep.equal(['1']);
		});

		it('deselects a member in the collection when its row is deselected', () => {
			host.collectionContext.selection.select('1');

			getTable()!.dispatchEvent(new UmbTableDeselectedEvent({ itemId: '1' }));

			expect(host.collectionContext.selection.getSelection()).to.deep.equal([]);
		});
	});
});
