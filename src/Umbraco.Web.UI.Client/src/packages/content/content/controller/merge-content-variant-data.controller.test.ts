import { expect } from '@open-wc/testing';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import {
	UmbPropertyValueIndex,
	type ManifestPropertyValueResolver,
	type UmbPropertyValueData,
	type UmbPropertyValueResolver,
} from '@umbraco-cms/backoffice/property';
import { UmbVariantId, type UmbEntityVariantModel, type UmbVariantDataModel } from '@umbraco-cms/backoffice/variant';
import { UmbMergeContentVariantDataController } from './merge-content-variant-data.controller.js';
import type { UmbContentLikeDetailModel, UmbEntryValueModel, UmbPotentialContentValueModel } from '../types.js';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';

@customElement('umb-test-controller-host')
export class UmbTestControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

type TestPropertyValueNestedType = {
	nestedValue: UmbPotentialContentValueModel;
};

export class TestPropertyValueResolver implements UmbPropertyValueResolver<
	UmbPropertyValueData<TestPropertyValueNestedType>,
	UmbPotentialContentValueModel,
	UmbVariantDataModel
> {
	async processValues(
		property: UmbPropertyValueData<TestPropertyValueNestedType>,
		valuesCallback: (
			values: Array<UmbPotentialContentValueModel>,
		) => Promise<Array<UmbPotentialContentValueModel> | undefined>,
	) {
		if (property.value) {
			const processedValues = await valuesCallback([property.value.nestedValue]);
			return {
				...property,
				value: {
					nestedValue: processedValues?.[0] ?? property.value.nestedValue,
				} as TestPropertyValueNestedType,
			} as UmbPropertyValueData<TestPropertyValueNestedType>;
		}
		return property;
	}

	destroy(): void {}
}

type TestBlockValueType = {
	contentData: Array<{ key: string; values: Array<UmbPotentialContentValueModel> }>;
};

/**
 * Mirrors UmbBlockValueResolver._processValueBlockData: the values callback is invoked
 * once per contentData entry, in array order.
 */
export class TestBlockValueResolver implements UmbPropertyValueResolver<
	UmbPropertyValueData<TestBlockValueType>,
	UmbPotentialContentValueModel,
	UmbVariantDataModel
> {
	async processValues(
		property: UmbPropertyValueData<TestBlockValueType>,
		valuesCallback: (
			values: Array<UmbPotentialContentValueModel>,
			groupIdentifier?: string,
		) => Promise<Array<UmbPotentialContentValueModel> | undefined>,
	) {
		if (property.value) {
			const contentData = await Promise.all(
				property.value.contentData.map(async (entry) => ({
					...entry,
					values: (await valuesCallback(entry.values, `contentData:${entry.key}`)) ?? [],
				})),
			);
			return { ...property, value: { ...property.value, contentData } };
		}
		return property;
	}

	destroy(): void {}
}

const blockValue = (contentData: TestBlockValueType['contentData']) => ({
	editorAlias: 'test-block-editor',
	alias: 'blocks',
	culture: null,
	segment: null,
	entityType: '',
	value: { contentData },
});

const innerValue = (culture: string | null, value: string): UmbPotentialContentValueModel => ({
	editorAlias: 'some-editor',
	alias: 'text',
	culture,
	segment: null,
	value,
});

/** A block holding one `text` value per culture, keyed by culture. */
const block = (key: string, valuesByCulture: Record<string, string>) => ({
	key,
	values: Object.entries(valuesByCulture).map(([culture, value]) => innerValue(culture, value)),
});

/** Registers a property value resolver for the duration of each test in the current describe. */
const useResolver = (alias: string, api: ManifestPropertyValueResolver['api'], forEditorAlias: string) => {
	beforeEach(async () => {
		umbExtensionsRegistry.register({
			type: 'propertyValueResolver',
			name: alias,
			alias,
			api,
			forEditorAlias,
		} as ManifestPropertyValueResolver);
	});

	afterEach(async () => {
		umbExtensionsRegistry.unregister(alias);
	});
};

describe('UmbMergeContentVariantDataController', () => {
	describe('Block-shaped resolver', () => {
		useResolver('Umb.Test.Resolver.Block', TestBlockValueResolver, 'test-block-editor');

		it('pairs inner values by block key, not by array position', async () => {
			const ctrlHost = new UmbTestControllerHostElement();
			const ctrl = new UmbMergeContentVariantDataController(ctrlHost);

			// Persisted: three blocks, each with a Danish and a German value.
			const persistedData: UmbContentLikeDetailModel = {
				values: [
					blockValue([
						block('block-a', { da: 'a-da', de: 'a-de' }),
						block('block-b', { da: 'b-da', de: 'b-de' }),
						block('block-c', { da: 'c-da', de: 'c-de' }),
					]),
				],
			};

			// Draft: the first block has been deleted, so every remaining block now sits one
			// position earlier than it does in the persisted data.
			const runtimeData: UmbContentLikeDetailModel = {
				values: [
					blockValue([
						block('block-b', { da: 'b-da', de: 'b-de-edited' }),
						block('block-c', { da: 'c-da', de: 'c-de-edited' }),
					]),
				],
			};

			// Saving German only: Danish values must be carried over from the persisted data.
			const variants = [new UmbVariantId('de')];
			const result = await ctrl.process(persistedData, runtimeData, variants, [
				...variants,
				UmbVariantId.CreateInvariant(),
			]);

			const blocks = (result.values[0].value as TestBlockValueType).contentData;
			const textOf = (key: string, culture: string) =>
				blocks.find((b) => b.key === key)?.values.find((v) => v.culture === culture)?.value;

			// The German edits must land on their own blocks.
			expect(textOf('block-b', 'de'), 'block-b German').to.equal('b-de-edited');
			expect(textOf('block-c', 'de'), 'block-c German').to.equal('c-de-edited');

			// The Danish values must be carried over onto their own blocks, not shifted onto
			// the block that took the deleted one's position.
			expect(textOf('block-b', 'da'), 'block-b Danish').to.equal('b-da');
			expect(textOf('block-c', 'da'), 'block-c Danish').to.equal('c-da');
		});

		it('pairs a draft value that omits its culture with the persisted value that has a null culture', async () => {
			const ctrlHost = new UmbTestControllerHostElement();
			const ctrl = new UmbMergeContentVariantDataController(ctrlHost);

			const persistedData: UmbContentLikeDetailModel = {
				values: [blockValue([block('block-a', { da: 'a-da', de: 'a-de' })])],
			};

			const draftBlockValue = blockValue([block('block-a', { da: 'a-da', de: 'a-de-edited' })]);
			const { culture: _omitted, ...draftWithoutCulture } = draftBlockValue;
			const runtimeData = { values: [draftWithoutCulture] } as unknown as UmbContentLikeDetailModel;

			const variants = [new UmbVariantId('de')];
			const result = await ctrl.process(persistedData, runtimeData, variants, [
				...variants,
				UmbVariantId.CreateInvariant(),
			]);

			expect(result.values.length).to.equal(1);
			const blocks = (result.values[0].value as TestBlockValueType).contentData;
			const textOf = (culture: string) => blocks[0].values.find((v) => v.culture === culture)?.value;
			expect(textOf('de'), 'German edit').to.equal('a-de-edited');
			expect(textOf('da'), 'Danish carried over').to.equal('a-da');
		});

		describe('with supplied value indexes', () => {
			class UmbCountingValueIndex extends UmbPropertyValueIndex<UmbPotentialContentValueModel> {
				lookups = 0;
				override find(alias: string, variantId?: UmbVariantId) {
					this.lookups++;
					return super.find(alias, variantId);
				}
			}

			const persistedData = (): UmbContentLikeDetailModel => ({
				values: [
					blockValue([block('block-a', { da: 'a-da', de: 'a-de' }), block('block-b', { da: 'b-da', de: 'b-de' })]),
				],
			});
			const runtimeData = (): UmbContentLikeDetailModel => ({
				values: [blockValue([block('block-b', { da: 'b-da', de: 'b-de-edited' })])],
			});
			const variants = [new UmbVariantId('de')];
			const variantsToStore = [...variants, UmbVariantId.CreateInvariant()];

			it('merges to the same result as when it builds its own indexes', async () => {
				const persisted = persistedData();
				const runtime = runtimeData();

				const expected = await new UmbMergeContentVariantDataController(new UmbTestControllerHostElement()).process(
					persisted,
					runtime,
					variants,
					variantsToStore,
				);

				const ctrl = new UmbMergeContentVariantDataController(new UmbTestControllerHostElement());
				ctrl.setPersistedValuesIndex(new UmbPropertyValueIndex(persisted.values));
				ctrl.setDraftValuesIndex(new UmbPropertyValueIndex(runtime.values));
				const result = await ctrl.process(persisted, runtime, variants, variantsToStore);

				expect(result.values).to.deep.equal(expected.values);
			});

			it('looks top-level values up in the supplied indexes', async () => {
				const persisted = persistedData();
				const runtime = runtimeData();
				const persistedIndex = new UmbCountingValueIndex(persisted.values);
				const draftIndex = new UmbCountingValueIndex(runtime.values);

				const ctrl = new UmbMergeContentVariantDataController(new UmbTestControllerHostElement());
				ctrl.setPersistedValuesIndex(persistedIndex);
				ctrl.setDraftValuesIndex(draftIndex);
				await ctrl.process(persisted, runtime, variants, variantsToStore);

				expect(persistedIndex.lookups, 'persisted index lookups').to.be.greaterThan(0);
				expect(draftIndex.lookups, 'draft index lookups').to.be.greaterThan(0);
			});

			it('lets several controllers share the same indexes', async () => {
				const persisted = persistedData();
				const runtime = runtimeData();
				const persistedIndex = new UmbPropertyValueIndex(persisted.values);
				const draftIndex = new UmbPropertyValueIndex(runtime.values);

				const merge = async (variant: UmbVariantId) => {
					const ctrl = new UmbMergeContentVariantDataController(new UmbTestControllerHostElement());
					ctrl.setPersistedValuesIndex(persistedIndex);
					ctrl.setDraftValuesIndex(draftIndex);
					return ctrl.process(persisted, runtime, [variant], [variant, UmbVariantId.CreateInvariant()]);
				};
				const expectedFor = async (variant: UmbVariantId) =>
					new UmbMergeContentVariantDataController(new UmbTestControllerHostElement()).process(
						persisted,
						runtime,
						[variant],
						[variant, UmbVariantId.CreateInvariant()],
					);

				for (const variant of [new UmbVariantId('da'), new UmbVariantId('de')]) {
					expect((await merge(variant)).values, variant.toString()).to.deep.equal((await expectedFor(variant)).values);
				}
			});
		});

		it('sorts inner block values by culture, invariant first', async () => {
			const ctrlHost = new UmbTestControllerHostElement();
			const ctrl = new UmbMergeContentVariantDataController(ctrlHost);

			const data: UmbContentLikeDetailModel = {
				values: [
					blockValue([
						{
							key: 'block-a',
							values: [innerValue('en-us', 'a-en'), innerValue(null, 'a-invariant'), innerValue('da-dk', 'a-da')],
						},
					]),
				],
			};

			const variants = [new UmbVariantId('en-us'), new UmbVariantId('da-dk')];
			const result = await ctrl.process(data, data, variants, [...variants, UmbVariantId.CreateInvariant()]);

			const blocks = (result.values[0].value as TestBlockValueType).contentData;
			expect(blocks[0].values.map((v) => v.culture)).to.deep.equal([null, 'da-dk', 'en-us']);
		});
	});

	describe('Simple resolver', () => {
		useResolver('Umb.Test.Resolver.1', TestPropertyValueResolver, 'test-editor');

		it('transfers inner values of select variants', async () => {
			const ctrlHost = new UmbTestControllerHostElement();
			const ctrl = new UmbMergeContentVariantDataController(ctrlHost);

			const persistedData: UmbContentLikeDetailModel = {
				values: [
					{
						editorAlias: 'test-editor',
						alias: 'test',
						culture: null,
						segment: null,

						value: {
							nestedValue: {
								editorAlias: 'some-editor',
								alias: 'some',
								culture: null,
								segment: null,
								value: 'saved-nested-value-invariant',
							},
						},
					},
				],
			};

			const runtimeData: UmbContentLikeDetailModel = {
				values: [
					{
						editorAlias: 'test-editor',
						alias: 'test',
						culture: null,
						segment: null,

						value: {
							nestedValue: {
								editorAlias: 'some-editor',
								alias: 'some',
								value: 'updated-nested-value-invariant',
							},
						},
					},
				],
			};

			const result = await ctrl.process(persistedData, runtimeData, [], [UmbVariantId.CreateInvariant()]);

			expect((result.values[0].value as TestPropertyValueNestedType).nestedValue.value).to.be.equal(
				'updated-nested-value-invariant',
			);
		});

		it('does not transfers inner values of a not selected variant', async () => {
			const ctrlHost = new UmbTestControllerHostElement();
			const ctrl = new UmbMergeContentVariantDataController(ctrlHost);

			const persistedData: UmbContentLikeDetailModel = {
				values: [
					{
						editorAlias: 'test-editor',
						alias: 'test',
						culture: null,
						segment: null,

						value: {
							nestedValue: {
								editorAlias: 'some-editor',
								alias: 'some',
								culture: null,
								segment: null,
								value: 'saved-nested-value-invariant',
							},
						},
					},
				],
			};

			const runtimeData: UmbContentLikeDetailModel = {
				values: [
					{
						editorAlias: 'test-editor',
						alias: 'test',
						culture: null,
						segment: null,

						value: {
							nestedValue: {
								editorAlias: 'some-editor',
								alias: 'some',
								value: 'updated-nested-value-invariant',
							},
						},
					},
				],
			};

			const variants = [new UmbVariantId('da')];
			const result = await ctrl.process(persistedData, runtimeData, variants, variants);

			expect((result.values[0].value as TestPropertyValueNestedType).nestedValue.value).to.be.equal(
				'saved-nested-value-invariant',
			);
		});
	});

	describe('Inner variants', () => {
		type TestExposeModel = UmbVariantDataModel & { contentKey: string; source: string };
		type TestExposeValueType = { expose: Array<TestExposeModel> };

		class TestExposeResolver implements UmbPropertyValueResolver<
			UmbPropertyValueData<TestExposeValueType>,
			UmbPotentialContentValueModel,
			TestExposeModel
		> {
			static compareCalls = 0;

			async processVariants(
				property: UmbPropertyValueData<TestExposeValueType>,
				variantsCallback: (values: Array<TestExposeModel>) => Promise<Array<TestExposeModel> | undefined>,
			) {
				if (!property.value) return property;
				const expose = (await variantsCallback(property.value.expose)) ?? [];
				return { ...property, value: { ...property.value, expose } };
			}

			compareVariants(a: TestExposeModel, b: TestExposeModel) {
				TestExposeResolver.compareCalls++;
				return a.contentKey === b.contentKey && a.culture === b.culture;
			}

			destroy(): void {}
		}

		class TestKeyedExposeResolver extends TestExposeResolver {
			variantKey(variant: TestExposeModel) {
				return `${variant.contentKey}|${variant.culture}`;
			}
		}

		useResolver('Umb.Test.Resolver.Expose', TestExposeResolver, 'test-expose-editor');
		useResolver('Umb.Test.Resolver.KeyedExpose', TestKeyedExposeResolver, 'test-keyed-expose-editor');

		beforeEach(() => {
			TestExposeResolver.compareCalls = 0;
		});

		const expose = (source: string, entries: Array<string>): Array<TestExposeModel> =>
			entries.map((entry) => {
				const [contentKey, culture] = entry.split('|');
				return { contentKey, culture, source };
			});

		const exposeValue = (editorAlias: string, value: Array<TestExposeModel>) => ({
			editorAlias,
			alias: 'blocks',
			culture: null,
			segment: null,
			entityType: '',
			value: { expose: value },
		});

		// Covers variants present on both sides, on one side only, in stored and not stored cultures,
		// and duplicates on both sides, where the first occurrence must win.
		const persistedExpose = [
			...expose('persisted', ['a|da', 'a|en', 'b|da', 'b|en', 'c|da', 'e|en']),
			...expose('persisted-duplicate', ['a|da', 'b|en']),
		];
		const draftExpose = [
			...expose('draft', ['d|en', 'a|da', 'a|en', 'b|en', 'c|da', 'd|da']),
			...expose('draft-duplicate', ['d|en']),
		];

		const merge = async (editorAlias: string) => {
			const ctrl = new UmbMergeContentVariantDataController(new UmbTestControllerHostElement());
			const result = await ctrl.process(
				{ values: [exposeValue(editorAlias, persistedExpose)] },
				{ values: [exposeValue(editorAlias, draftExpose)] },
				[],
				[UmbVariantId.CreateInvariant(), new UmbVariantId('en')],
			);
			return (result.values[0].value as TestExposeValueType).expose;
		};

		it('merges to the same result whether variants are matched by key or by comparing pairs', async () => {
			const byKey = await merge('test-keyed-expose-editor');
			const byPairs = await merge('test-expose-editor');

			expect(byKey).to.deep.equal(byPairs);
			expect(byKey.map((x) => `${x.contentKey}|${x.culture}|${x.source}`)).to.deep.equal([
				'a|da|persisted',
				'a|en|draft',
				'b|da|persisted',
				'b|en|draft',
				'c|da|persisted',
				'd|en|draft',
			]);
		});

		it('matches variants by key without comparing pairs when the resolver supplies a key', async () => {
			await merge('test-keyed-expose-editor');
			expect(TestExposeResolver.compareCalls).to.equal(0);
		});
	});

	describe('Variant ordering', () => {
		const variant =(culture: string | null, segment: string | null = null) =>
			({ culture, segment, name: `${culture}-${segment}` }) as unknown as UmbEntityVariantModel;

		it('places a draft-only culture by culture, not at the end', async () => {
			const ctrlHost = new UmbTestControllerHostElement();
			const ctrl = new UmbMergeContentVariantDataController(ctrlHost);

			const persistedData = { values: [], variants: [variant('da-dk'), variant('zz-zz')] };
			const runtimeData = { values: [], variants: [variant('da-dk'), variant('zz-zz'), variant('en-us')] };

			const variants = [new UmbVariantId('da-dk'), new UmbVariantId('en-us'), new UmbVariantId('zz-zz')];
			const result = await ctrl.process(persistedData, runtimeData, variants, variants);

			expect(result.variants!.map((v) => v.culture)).to.deep.equal(['da-dk', 'en-us', 'zz-zz']);
		});
	});

	describe('Value ordering', () => {
		const value = (alias: string, culture: string | null, segment: string | null = null): UmbEntryValueModel => ({
			editorAlias: 'some-editor',
			alias,
			culture,
			segment,
			value: `${alias}-${culture}-${segment}`,
		});

		it('sorts values by culture, invariant first', async () => {
			const ctrlHost = new UmbTestControllerHostElement();
			const ctrl = new UmbMergeContentVariantDataController(ctrlHost);

			const data: UmbContentLikeDetailModel = {
				values: [value('title', 'en-us'), value('title', null), value('title', 'da-dk')],
			};

			const variants = [new UmbVariantId('en-us'), new UmbVariantId('da-dk')];
			const result = await ctrl.process(data, data, variants, [...variants, UmbVariantId.CreateInvariant()]);

			expect(result.values.map((v) => v.culture)).to.deep.equal([null, 'da-dk', 'en-us']);
		});

		it('sorts values sharing a culture by segment, invariant segment first', async () => {
			const ctrlHost = new UmbTestControllerHostElement();
			const ctrl = new UmbMergeContentVariantDataController(ctrlHost);

			const data: UmbContentLikeDetailModel = {
				values: [value('title', 'en-us', 's2'), value('title', 'en-us', null), value('title', 'en-us', 's1')],
			};

			const variants = [new UmbVariantId('en-us')];
			const result = await ctrl.process(data, data, variants, [...variants, UmbVariantId.CreateInvariant()]);

			expect(result.values.map((v) => v.segment)).to.deep.equal([null, 's1', 's2']);
		});

		it('parses the segment values of a processed culture', async () => {
			const ctrlHost = new UmbTestControllerHostElement();
			const ctrl = new UmbMergeContentVariantDataController(ctrlHost);

			const persistedData: UmbContentLikeDetailModel = {
				values: [{ ...value('title', 'en-us', 's1'), value: 'old' }],
			};
			const runtimeData: UmbContentLikeDetailModel = {
				values: [{ ...value('title', 'en-us', 's1'), value: 'new' }],
			};

			const variants = [new UmbVariantId('en-us')];
			const result = await ctrl.process(persistedData, runtimeData, variants, [
				...variants,
				UmbVariantId.CreateInvariant(),
			]);

			expect(result.values.find((v) => v.segment === 's1')?.value).to.equal('new');
		});

		it('keeps the persisted segment values of a culture that is not being processed', async () => {
			const ctrlHost = new UmbTestControllerHostElement();
			const ctrl = new UmbMergeContentVariantDataController(ctrlHost);

			const persistedData: UmbContentLikeDetailModel = {
				values: [
					{ ...value('title', 'en-us', 's1'), value: 'old-en' },
					{ ...value('title', 'da-dk', 's1'), value: 'old-da' },
				],
			};
			const runtimeData: UmbContentLikeDetailModel = {
				values: [
					{ ...value('title', 'en-us', 's1'), value: 'new-en' },
					{ ...value('title', 'da-dk', 's1'), value: 'new-da' },
				],
			};

			const variants = [new UmbVariantId('en-us')];
			const result = await ctrl.process(persistedData, runtimeData, variants, [
				...variants,
				UmbVariantId.CreateInvariant(),
			]);

			const valueOf = (culture: string) =>
				result.values.find((v) => v.culture === culture && v.segment === 's1')?.value;
			expect(valueOf('en-us')).to.equal('new-en');
			expect(valueOf('da-dk')).to.equal('old-da');
		});

		it('places a draft-only new culture by culture, not at the end', async () => {
			const ctrlHost = new UmbTestControllerHostElement();
			const ctrl = new UmbMergeContentVariantDataController(ctrlHost);

			const persistedData: UmbContentLikeDetailModel = {
				values: [value('title', null), value('title', 'en-us')],
			};
			const runtimeData: UmbContentLikeDetailModel = {
				values: [value('title', null), value('title', 'en-us'), value('title', 'da-dk')],
			};

			const variants = [new UmbVariantId('en-us'), new UmbVariantId('da-dk')];
			const result = await ctrl.process(persistedData, runtimeData, variants, [
				...variants,
				UmbVariantId.CreateInvariant(),
			]);

			expect(result.values.map((v) => v.culture)).to.deep.equal([null, 'da-dk', 'en-us']);
		});

		it('sorts values sharing a culture and segment by alias, ordinally', async () => {
			const ctrlHost = new UmbTestControllerHostElement();
			const ctrl = new UmbMergeContentVariantDataController(ctrlHost);

			// Deliberately out of alias order, mirroring the Management API's
			// OrderBy(Culture).ThenBy(Segment).ThenBy(Alias) so unchanged values keep the same array
			// position the backend returns after a save and reload. [NL]
			const data: UmbContentLikeDetailModel = {
				values: [value('zzz-alias', 'da-dk'), value('aaa-alias', 'da-dk'), value('title', 'en-us')],
			};

			const variants = [new UmbVariantId('da-dk'), new UmbVariantId('en-us')];
			const result = await ctrl.process(data, data, variants, variants);

			expect(result.values.map((v) => v.alias)).to.deep.equal(['aaa-alias', 'zzz-alias', 'title']);
		});
	});
});
