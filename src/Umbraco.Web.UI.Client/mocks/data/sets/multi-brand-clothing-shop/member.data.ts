import type { UmbMockMemberModel } from '../../mock-data-set.types.js';
import { MemberKindModel } from '@umbraco-cms/backoffice/external/backend-api';
import { CUSTOMER_MEMBER_TYPE_ID } from './member-type.data.js';
import { LITTLE_ONES_CLUB_ID, OUTDOOR_SHOP_CLUB_ID, VIP_ID } from './member-group.data.js';

type UmbMbcsMemberRow = [name: string, phone: string, newsletter: boolean, shop: string, groups: Array<string>];

const rows: Array<UmbMbcsMemberRow> = [
	['Astrid Nielsen', '+45 20 11 22 01', true, 'Little Ones', [LITTLE_ONES_CLUB_ID]],
	['Magnus Dahl', '+45 20 11 22 02', false, 'Outdoor Shop', [OUTDOOR_SHOP_CLUB_ID]],
	['Ida Kristensen', '+45 20 11 22 03', true, 'Little Ones', [LITTLE_ONES_CLUB_ID, VIP_ID]],
	['Emil Sørensen', '+45 20 11 22 04', true, 'Outdoor Shop', [OUTDOOR_SHOP_CLUB_ID]],
	['Sofie Andersen', '+45 20 11 22 05', false, 'Little Ones', [LITTLE_ONES_CLUB_ID]],
	['Oscar Berg', '+45 20 11 22 06', true, 'Outdoor Shop', [OUTDOOR_SHOP_CLUB_ID, VIP_ID]],
	['Clara Jensen', '+45 20 11 22 07', true, 'Little Ones', [LITTLE_ONES_CLUB_ID, OUTDOOR_SHOP_CLUB_ID]],
	['Noah Larsen', '+45 20 11 22 08', false, 'Outdoor Shop', [OUTDOOR_SHOP_CLUB_ID]],
];

export const data: Array<UmbMockMemberModel> = rows.map(([name, phone, newsletter, shop, groups], index) => {
	const username = name.toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/ø/g, 'o').replace(/\s+/g, '.');
	return {
		id: `mbcs-member-${index + 1}-id`,
		email: `${username}@example.com`,
		username: `${username}@example.com`,
		failedPasswordAttempts: 0,
		groups,
		isApproved: true,
		isLockedOut: false,
		isTwoFactorEnabled: false,
		lastLockoutDate: null,
		lastLoginDate: null,
		lastPasswordChangeDate: null,
		memberType: { id: CUSTOMER_MEMBER_TYPE_ID, icon: 'icon-user' },
		values: [
			{ editorAlias: 'Umbraco.TextBox', alias: 'phone', value: phone },
			{ editorAlias: 'Umbraco.TrueFalse', alias: 'newsletter', value: newsletter },
			{ editorAlias: 'Umbraco.TextBox', alias: 'preferredShop', value: shop },
		],
		variants: [
			{
				culture: null,
				segment: null,
				name,
				createDate: '2026-01-20T10:00:00.000Z',
				updateDate: '2026-01-20T10:00:00.000Z',
			},
		],
		kind: MemberKindModel.DEFAULT,
		flags: [],
	};
});
