import { UMB_RICH_TEXT_DIFF_MARKUP_ALIAS } from './constants.js';
import { UmbBlockRtePropertyValueDiffApi } from './property-value-diff-block-rte.api.js';
import { expect } from '@open-wc/testing';
import { UmbBlockPropertyValueDiffApi } from '@umbraco-cms/backoffice/block';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import type {
	UmbPropertyValueDiffArgs,
	UmbPropertyValueDiffModel,
	UmbPropertyValueEntriesDiffModel,
} from '@umbraco-cms/backoffice/property';

@customElement('umb-test-block-rte-diff-host')
class UmbTestBlockRteDiffHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

const richText = (markup: string) => ({ markup, blocks: null });

// A rich text value holding one block, `a`, whose headline is given.
const withBlock = (markup: string, headline: string) => ({
	markup: markup + '<umb-rte-block data-content-key="a"></umb-rte-block>',
	blocks: {
		layout: { 'Umbraco.RichText': [{ contentKey: 'a' }] },
		contentData: [{ key: 'a', contentTypeKey: 'card', values: [{ alias: 'headline', value: headline }] }],
		settingsData: [],
		expose: [],
	},
});

const expectEntries = (diff: UmbPropertyValueDiffModel): UmbPropertyValueEntriesDiffModel => {
	if (diff.type !== 'entries') throw new Error(`Expected a comparison by part, got a ${diff.type} comparison.`);
	return diff;
};

// Compares blocks without loading their element types, as a whole value: changed or not.
class UmbTestBlockPropertyValueDiffApi extends UmbBlockPropertyValueDiffApi {
	override async diff(args: UmbPropertyValueDiffArgs): Promise<UmbPropertyValueDiffModel> {
		const changed = JSON.stringify(args.before) !== JSON.stringify(args.after);
		const entries = changed
			? [{ key: 'a', kind: 'changed' as const, path: [], label: { name: 'Card' }, properties: [] }]
			: [];
		return { type: 'entries', changed, entries };
	}
}

class UmbTestBlockRtePropertyValueDiffApi extends UmbBlockRtePropertyValueDiffApi {
	protected override createBlockDiff() {
		return new UmbTestBlockPropertyValueDiffApi(this);
	}
}

describe('UmbBlockRtePropertyValueDiffApi', () => {
	let host: UmbTestBlockRteDiffHostElement;
	let api: UmbTestBlockRtePropertyValueDiffApi;

	beforeEach(() => {
		host = new UmbTestBlockRteDiffHostElement();
		document.body.appendChild(host);
		api = new UmbTestBlockRtePropertyValueDiffApi(host);
	});

	afterEach(() => {
		api.destroy();
		host.remove();
	});

	const diff = (before: unknown, after: unknown) => api.diff({ before, after, editorAlias: 'Umbraco.RichText' });

	it('compares the text a reader sees', async () => {
		const result = await diff(richText('<p>Renew by <b>June</b>.</p>'), richText('<p>Renew by <b>July</b>.</p>'));
		if (result.type !== 'text') throw new Error('Expected a text comparison.');
		expect(result.formattingOnly).to.be.undefined;
		expect(result.changes.filter((x) => x.removed).map((x) => x.value.trim())).to.deep.equal(['June']);
	});

	it('says when only the formatting changed', async () => {
		const result = await diff(richText('<p>Fees</p>'), richText('<h2>Fees</h2>'));
		expect(result.changed).to.be.true;
		expect(result.type === 'text' && result.formattingOnly).to.be.true;
	});

	it('does not count the placing of a block as formatting', async () => {
		const result = await diff(
			richText('<p>Fees</p>'),
			richText('<p>Fees</p><umb-rte-block data-content-key="b"></umb-rte-block>'),
		);
		expect(result.changed).to.be.false;
	});

	it('reports a change in a block though the text is the same', async () => {
		const result = expectEntries(await diff(withBlock('<p>Fees</p>', 'Old'), withBlock('<p>Fees</p>', 'New')));
		expect(result.changed).to.be.true;
		expect(result.entries.map((x) => x.key)).to.deep.equal(['a']);
		expect(result.properties).to.deep.equal([]);
	});

	it('reports a change to the text beside the blocks', async () => {
		const result = expectEntries(
			await diff(withBlock('<p>Fees</p>', 'Same'), withBlock('<p>Fees and deadlines</p>', 'Same')),
		);
		expect(result.properties?.map((x) => x.alias)).to.deep.equal([UMB_RICH_TEXT_DIFF_MARKUP_ALIAS]);
		expect(result.entries).to.deep.equal([]);
	});

	it('reads a value stored as JSON or as plain markup', async () => {
		expect(await api.toText(JSON.stringify(richText('<p>One</p>')))).to.equal('One');
		expect(await api.toText('<p>Two</p>')).to.equal('Two');
	});
});
