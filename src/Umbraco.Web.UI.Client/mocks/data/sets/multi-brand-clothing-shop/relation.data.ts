import type { UmbMockRelationModel } from '../../mock-data-set.types.js';
import { mbcsId } from './ids.js';

const CREATE_DATE = '2026-01-15T10:00:00';
const RELATION_TYPE_ID = 'relationType1';

const relation = (index: number, parentId: string, childId: string, comment: string): UmbMockRelationModel => ({
	id: `mbcs-relation-${index}-id`,
	parent: { id: parentId },
	child: { id: childId },
	relationType: { id: RELATION_TYPE_ID },
	createDate: CREATE_DATE,
	comment,
});

export const data: Array<UmbMockRelationModel> = [
	relation(1, mbcsId('document', 1), mbcsId('document', 2), 'Sister shop'),
	relation(2, mbcsId('document', 10021), mbcsId('document', 30021), 'Care guide for this product'),
];
