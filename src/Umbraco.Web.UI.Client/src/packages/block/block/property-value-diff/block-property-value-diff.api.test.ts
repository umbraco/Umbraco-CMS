import { UmbBlockPropertyValueDiffApi } from './block-property-value-diff.api.js';
import { UMB_BLOCK_DIFF_LIBRARY_ELEMENT_ALIAS, UMB_BLOCK_DIFF_SIZE_ALIAS } from './constants.js';
import {
	UmbBlockDiffSchemaController,
	type UmbBlockDiffBlockConfigModel,
	type UmbBlockDiffElementTypeModel,
} from './block-diff-schema.controller.js';
import { umbTestBlockTypes, umbExpectEntries, umbTestBlockGrid as grid } from './block-value.test-utils.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';

const TEXT = umbTestBlockTypes.text;

@customElement('umb-test-block-diff-host')
class UmbTestBlockDiffHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

// Names every block "Text" with a label that reads its headline, without loading element types or data types.
class UmbTestBlockDiffSchemaController extends UmbBlockDiffSchemaController {
	override async elementType(): Promise<UmbBlockDiffElementTypeModel> {
		return { name: 'Text', properties: new Map([['headline', { name: 'Headline', order: 0 }]]) };
	}
	override async blockConfig(): Promise<UmbBlockDiffBlockConfigModel> {
		return { labels: new Map([[TEXT, '{=headline}']]), areas: new Map() };
	}
}

class UmbTestBlockPropertyValueDiffApi extends UmbBlockPropertyValueDiffApi {
	protected override createSchema() {
		return new UmbTestBlockDiffSchemaController(this);
	}
}

describe('UmbBlockPropertyValueDiffApi', () => {
	let host: UmbTestBlockDiffHostElement;
	let api: UmbTestBlockPropertyValueDiffApi;

	beforeEach(() => {
		host = new UmbTestBlockDiffHostElement();
		document.body.appendChild(host);
		api = new UmbTestBlockPropertyValueDiffApi(host);
	});

	afterEach(() => {
		api.destroy();
		host.remove();
	});

	const diff = (before: unknown, after: unknown) =>
		api.diff({ before: before as never, after: after as never, editorAlias: 'Umbraco.BlockGrid' });

	it('reports no change for the same value', async () => {
		const value = grid([{ key: 'a', headline: 'Welcome' }]);
		const result = await diff(value, value);
		expect(result.changed).to.be.false;
	});

	it('reports the changed field of a block', async () => {
		const result = umbExpectEntries(
			await diff(grid([{ key: 'a', headline: 'Welcome' }]), grid([{ key: 'a', headline: 'Welcome to licensing' }])),
		);
		expect(result.entries).to.have.lengthOf(1);
		expect(result.entries[0].kind).to.equal('changed');
		expect(result.entries[0].properties.map((x) => [x.alias, x.label])).to.deep.equal([['headline', 'Headline']]);
		expect(result.entries[0].label).to.include({ name: 'Text', markdown: '{=headline}' });
		// The label reads the headline, so it needs no excerpt.
		expect(result.entries[0].label.excerpt).to.be.undefined;
	});

	it('reports a resize as a change of size', async () => {
		const result = umbExpectEntries(
			await diff(grid([{ key: 'a', columnSpan: 12 }]), grid([{ key: 'a', columnSpan: 6 }])),
		);
		expect(result.entries[0].properties.map((x) => x.alias)).to.deep.equal([UMB_BLOCK_DIFF_SIZE_ALIAS]);
	});

	it('reports a moved block with its positions', async () => {
		const result = umbExpectEntries(
			await diff(
				grid([
					{ key: 'a', headline: 'One' },
					{ key: 'b', headline: 'Two' },
					{ key: 'c', headline: 'Three' },
				]),
				grid([
					{ key: 'b', headline: 'Two' },
					{ key: 'c', headline: 'Three' },
					{ key: 'a', headline: 'One' },
				]),
			),
		);
		expect(result.entries.map((x) => [x.kind, x.key])).to.deep.equal([['moved', 'a']]);
		expect(result.entries[0].move?.from.index).to.equal(0);
		expect(result.entries[0].move?.to.index).to.equal(2);
	});

	it('follows a block deleted and added again', async () => {
		const result = umbExpectEntries(
			await diff(
				grid([{ key: 'old', headline: 'Fees and deadlines for renewal' }]),
				grid([{ key: 'new', headline: 'Fees and deadlines for renewal' }]),
			),
		);
		expect(result.entries.map((x) => x.kind)).to.deep.equal(['replaced']);
		expect(result.entries[0].properties).to.deep.equal([]);
	});

	it('reports a placement that refers to another library element, by key', async () => {
		const library = (contentKey: string) => ({
			layout: { 'Umbraco.BlockGrid': [{ key: 'placement', contentKey, isExternalContent: true }] },
			contentData: [],
			settingsData: [],
			expose: [],
		});
		const result = umbExpectEntries(await diff(library('first'), library('second')));
		expect(result.entries.map((x) => [x.kind, x.key])).to.deep.equal([['changed', 'placement']]);
		// Named as a library element, not by the element type of a block held in the value.
		expect(result.entries[0].label.name).to.not.equal('Text');
		const [property] = result.entries[0].properties;
		expect(property.alias).to.equal(UMB_BLOCK_DIFF_LIBRARY_ELEMENT_ALIAS);
		expect(property.diff.type === 'text' && property.diff.changes.map((x) => x.value)).to.deep.equal([
			'first',
			' → ',
			'second',
		]);
	});

	it('lists what an added block holds', async () => {
		const result = umbExpectEntries(await diff(grid([]), grid([{ key: 'a', headline: 'News' }])));
		expect(result.entries[0].kind).to.equal('added');
		expect(result.entries[0].content?.map((x) => ('text' in x ? x.text : undefined))).to.deep.equal(['News']);
	});
});
