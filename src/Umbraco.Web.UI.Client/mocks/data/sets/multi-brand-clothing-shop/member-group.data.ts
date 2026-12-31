import type { UmbMockMemberGroupModel } from '../../mock-data-set.types.js';

export const LITTLE_ONES_CLUB_ID = 'mbcs-member-group-little-ones-club-id';
export const OUTDOOR_SHOP_CLUB_ID = 'mbcs-member-group-outdoor-shop-club-id';
export const VIP_ID = 'mbcs-member-group-vip-id';

export const data: Array<UmbMockMemberGroupModel> = [
	{ id: LITTLE_ONES_CLUB_ID, name: 'Little Ones Club', flags: [] },
	{ id: OUTDOOR_SHOP_CLUB_ID, name: 'Outdoor Shop Club', flags: [] },
	{ id: VIP_ID, name: 'VIP', flags: [] },
];
