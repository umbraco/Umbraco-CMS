import type { UmbMemberPickerSearchResultItemElement } from './member-picker-search-result-item.element.js';
import type { UmbMemberSearchItemModel } from '../search/types.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import './member-picker-search-result-item.element.js';

const item = (icon: string | null): UmbMemberSearchItemModel =>
	({
		href: '',
		entityType: 'member',
		unique: 'member-1',
		name: 'Member 1',
		kind: 'Default',
		memberType: { unique: 'member-type-1', icon, collection: null },
		variants: [{ name: 'Member 1', culture: null }],
	}) as unknown as UmbMemberSearchItemModel;

describe('UmbMemberPickerSearchResultItemElement', () => {
	const renderIcon = async (icon: string | null) => {
		const element = await fixture<UmbMemberPickerSearchResultItemElement>(
			html`<umb-member-picker-search-result-item .item=${item(icon)}></umb-member-picker-search-result-item>`,
		);
		return element.shadowRoot?.querySelector('umb-ref-item')?.getAttribute('icon');
	};

	it('shows the member type icon', async () => {
		expect(await renderIcon('icon-users')).to.equal('icon-users');
	});

	it('falls back to the member icon when the member type has no icon', async () => {
		expect(await renderIcon('')).to.equal('icon-user');
	});
});
