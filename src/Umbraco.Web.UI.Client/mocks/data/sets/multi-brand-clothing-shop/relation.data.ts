import type { UmbMockRelationModel } from '../../mock-data-set.types.js';
import { mbcsId } from './ids.js';

const CREATE_DATE = '2026-01-15T10:00:00';
const RELATION_TYPE_ID = 'relationType1';

const relation = (
	index: number,
	parent: { id: string; name: string },
	child: { id: string; name: string },
	comment: string,
): UmbMockRelationModel => ({
	id: `mbcs-relation-${index}-id`,
	parent,
	child,
	relationType: { id: RELATION_TYPE_ID },
	createDate: CREATE_DATE,
	comment,
});

export const data: Array<UmbMockRelationModel> = [
	relation(
		1,
		{ id: mbcsId('document', 1), name: 'Little Ones Clothing Shop' },
		{ id: mbcsId('document', 2), name: 'The Outdoor Shop' },
		'Sister shop',
	),
	relation(
		2,
		{ id: mbcsId('document', 10021), name: 'Merino Wool Cardigan' },
		{ id: mbcsId('document', 30021), name: 'How to Wash Wool Without Shrinking It' },
		'Care guide for this product',
	),
];
