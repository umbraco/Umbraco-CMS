import { umbBuildBlockValueTree, type UmbBlockValueTree } from './block-value-tree.function.js';
import { umbCompareBlockValueTrees, type UmbBlockValueTreeChange } from './block-value-tree-compare.function.js';
import { umbTextSimilarity } from './text-similarity.function.js';
import { umbTestBlockTypes, umbTestBlockGrid, type UmbTestBlock } from './block-value.test-utils.js';
import { expect } from '@open-wc/testing';

const SECTION = umbTestBlockTypes.section;

// The text a test compares blocks by: their own text values only, a simplification of what the block diff reads.
const ownText = (tree: UmbBlockValueTree, key: string) =>
	tree.blocks
		.get(key)!
		.values.map((x) => (typeof x.value === 'string' ? x.value : ''))
		.join(' ');

function compare(before: Array<UmbTestBlock>, after: Array<UmbTestBlock>) {
	const a = umbBuildBlockValueTree(umbTestBlockGrid(before));
	const b = umbBuildBlockValueTree(umbTestBlockGrid(after));
	return umbCompareBlockValueTrees(a, b, {
		similarity: (x, y) => umbTextSimilarity(ownText(a, x.key), ownText(b, y.key)),
	});
}

const movedOf = (change: UmbBlockValueTreeChange | undefined) =>
	change && (change.kind === 'kept' || change.kind === 'replaced') ? change.moved : undefined;
const afterOf = (change: UmbBlockValueTreeChange) => (change.kind === 'removed' ? undefined : change.after);
const beforeOf = (change: UmbBlockValueTreeChange) => (change.kind === 'added' ? undefined : change.before);

describe('umbCompareBlockValueTrees', () => {
	it('keeps blocks that did not move', () => {
		const changes = compare([{ key: 'a' }, { key: 'b' }], [{ key: 'a', headline: 'edited' }, { key: 'b' }]);
		expect(changes.map((x) => [x.kind, movedOf(x)])).to.deep.equal([
			['kept', false],
			['kept', false],
		]);
	});

	it('does not move the blocks after an inserted block', () => {
		const changes = compare(
			[{ key: 'a' }, { key: 'b' }],
			[{ key: 'new', headline: 'fresh' }, { key: 'a' }, { key: 'b' }],
		);
		expect(changes.map((x) => x.kind)).to.deep.equal(['added', 'kept', 'kept']);
		expect(changes.some((x) => movedOf(x))).to.be.false;
	});

	it('moves only the block taken out of order', () => {
		const changes = compare([{ key: 'a' }, { key: 'b' }, { key: 'c' }], [{ key: 'b' }, { key: 'c' }, { key: 'a' }]);
		expect(changes.filter((x) => movedOf(x)).map(afterOf)).to.deep.equal(['a']);
	});

	it('does not move a block left at its position', () => {
		const changes = compare(
			[{ key: 'a' }, { key: 'c' }, { key: 'b' }, { key: 'd' }, { key: 'e' }],
			[{ key: 'd' }, { key: 'e' }, { key: 'b' }, { key: 'a' }, { key: 'c' }],
		);
		expect(movedOf(changes.find((x) => afterOf(x) === 'b'))).to.be.false;
	});

	it('follows a block into another area', () => {
		const changes = compare(
			[{ key: 's', type: SECTION, areas: { left: [{ key: 'x' }], right: [] } }],
			[{ key: 's', type: SECTION, areas: { left: [], right: [{ key: 'x' }] } }],
		);
		expect(changes.find((x) => afterOf(x) === 'x')).to.include({ kind: 'kept', moved: true });
	});

	it('lists a removed block once, counting what it held', () => {
		const changes = compare(
			[{ key: 'keep' }, { key: 's', type: SECTION, nested: [{ key: 'n1' }, { key: 'n2' }] }],
			[{ key: 'keep' }],
		);
		expect(changes).to.have.lengthOf(2);
		expect(changes[1]).to.include({ kind: 'removed', before: 's', descendants: 2 });
	});

	it('follows a block deleted and added again', () => {
		const changes = compare(
			[{ key: 'old', headline: 'Fees and deadlines for renewal' }],
			[{ key: 'new', headline: 'Fees and deadlines for renewal' }],
		);
		expect(changes).to.have.lengthOf(1);
		expect(changes[0]).to.include({ kind: 'replaced', before: 'old', after: 'new' });
	});

	it('does not pair unlike blocks', () => {
		const changes = compare([{ key: 'old', headline: 'Fees' }], [{ key: 'new', headline: 'Contact us today' }]);
		expect(changes.map((x) => x.kind)).to.deep.equal(['removed', 'added']);
	});

	it('reads blocks held by rich text', () => {
		const changes = compare(
			[{ key: 's', type: SECTION, richText: [{ key: 'r1' }, { key: 'r2' }] }],
			[{ key: 's', type: SECTION, richText: [{ key: 'r2' }, { key: 'r1' }] }],
		);
		expect(changes.filter((x) => movedOf(x))).to.have.lengthOf(1);
	});

	it('places a removed block after the block it followed', () => {
		const changes = compare(
			[{ key: 'a' }, { key: 'gone', headline: 'zzz' }, { key: 'b' }],
			[{ key: 'a' }, { key: 'b' }],
		);
		expect(changes.map(beforeOf)).to.deep.equal(['a', 'gone', 'b']);
	});

	it('follows a library placement by its layout key', () => {
		const library = (...placements: Array<[string, string]>) => ({
			layout: {
				'Umbraco.BlockList': placements.map(([key, contentKey]) => ({ key, contentKey, isExternalContent: true })),
			},
			contentData: [],
			settingsData: [],
			expose: [],
		});
		const before = umbBuildBlockValueTree(library(['one', 'element'], ['two', 'other']));
		const after = umbBuildBlockValueTree(library(['two', 'other'], ['one', 'element']));
		const changes = umbCompareBlockValueTrees(before, after, { similarity: () => 0 });
		expect(changes.filter((x) => movedOf(x)).map(afterOf)).to.deep.equal(['one']);
	});
});
