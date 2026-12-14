import type { UmbMockMemberTypeModel } from '../../mock-data-set.types.js';
import { DATA_TYPE_IDS, mbcsId } from './ids.js';

export const CUSTOMER_MEMBER_TYPE_ID = 'mbcs-member-type-customer-id';

const CONTAINER_ID = mbcsId('container', 9001);

const property = (index: number, alias: string, name: string, dataTypeId: string) => ({
	id: mbcsId('property', 9000 + index),
	container: { id: CONTAINER_ID },
	alias,
	name,
	description: null,
	isSensitive: false,
	visibility: { memberCanEdit: true, memberCanView: true },
	dataType: { id: dataTypeId },
	variesByCulture: false,
	variesBySegment: false,
	sortOrder: index,
	validation: { mandatory: false, mandatoryMessage: null, regEx: null, regExMessage: null },
	appearance: { labelOnTop: false },
});

export const data: Array<UmbMockMemberTypeModel> = [
	{
		id: CUSTOMER_MEMBER_TYPE_ID,
		name: 'Customer',
		description: 'A customer in the loyalty club.',
		alias: 'customer',
		icon: 'icon-user',
		properties: [
			property(1, 'phone', 'Phone', DATA_TYPE_IDS.textstring),
			property(2, 'newsletter', 'Newsletter', DATA_TYPE_IDS.toggle),
			property(3, 'preferredShop', 'Preferred shop', DATA_TYPE_IDS.textstring),
		],
		containers: [{ id: CONTAINER_ID, parent: null, name: 'Customer', type: 'Group', sortOrder: 0 }],
		allowedAsRoot: false,
		allowedInLibrary: false,
		variesByCulture: false,
		variesBySegment: false,
		isElement: false,
		compositions: [],
		parent: null,
		hasChildren: false,
		hasListView: false,
		noAccess: false,
		isFolder: false,
		flags: [],
	},
];
