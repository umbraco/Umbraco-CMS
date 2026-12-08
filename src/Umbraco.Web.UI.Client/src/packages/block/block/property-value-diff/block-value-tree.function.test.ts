import { umbBlockValueTreeRootOf, umbBuildBlockValueTree, umbRichTextBlocksOf } from './block-value-tree.function.js';
import { umbTestBlockGrid, umbTestBlockTypes } from './block-value.test-utils.js';
import { expect } from '@open-wc/testing';

const SECTION = umbTestBlockTypes.section;

describe('umbBuildBlockValueTree', () => {
	it('reads the blocks of areas, block values and rich text as nested blocks', () => {
		const tree = umbBuildBlockValueTree(
			umbTestBlockGrid([
				{ key: 's', type: SECTION, areas: { left: [{ key: 'a' }] }, nested: [{ key: 'n' }], richText: [{ key: 'r' }] },
			]),
		);
		expect(umbBlockValueTreeRootOf(tree).keys).to.deep.equal(['s']);
		expect(['a', 'n', 'r'].map((key) => tree.blocks.get(key)?.parentKey)).to.deep.equal(['s', 's', 's']);
		expect(tree.childContainers.get('s')?.map((x) => x.valueAlias ?? x.areaKey)).to.deep.equal([
			'items',
			'body',
			'left',
		]);
	});

	it('reads the size of a block in a grid', () => {
		const tree = umbBuildBlockValueTree(umbTestBlockGrid([{ key: 'a', columnSpan: 6 }]));
		expect(tree.blocks.get('a')).to.include({ columnSpan: 6, rowSpan: 1 });
	});

	it('reads each placement of a library element as a block', () => {
		const tree = umbBuildBlockValueTree({
			layout: {
				'Umbraco.BlockList': [
					{ key: 'one', contentKey: 'element', isExternalContent: true },
					{ key: 'two', contentKey: 'element', isExternalContent: true },
				],
			},
			contentData: [],
			settingsData: [],
			expose: [],
		});
		expect([...tree.blocks.values()].map((x) => [x.key, x.contentKey, x.external])).to.deep.equal([
			['one', 'element', true],
			['two', 'element', true],
		]);
	});

	it('reads nothing from a value that is not a block value', () => {
		expect(umbBuildBlockValueTree('not json').blocks.size).to.equal(0);
		expect(umbBuildBlockValueTree(undefined).blocks.size).to.equal(0);
	});
});

describe('umbRichTextBlocksOf', () => {
	const blocks = (placed: boolean) => ({
		layout: { 'Umbraco.RichText': placed ? [{ contentKey: 'a' }] : [] },
		contentData: [],
		settingsData: [],
		expose: [],
	});

	it('reads the blocks placed in a rich text value', () => {
		expect(umbRichTextBlocksOf({ markup: '', blocks: blocks(true) })).to.not.be.undefined;
	});

	it('counts an empty block value as no blocks', () => {
		expect(umbRichTextBlocksOf({ markup: '<p>Fees</p>', blocks: blocks(false) })).to.be.undefined;
		expect(umbRichTextBlocksOf({ markup: '<p>Fees</p>', blocks: null })).to.be.undefined;
	});
});
