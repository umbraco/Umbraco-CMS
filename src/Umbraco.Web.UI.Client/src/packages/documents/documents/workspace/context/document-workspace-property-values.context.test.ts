import { expect } from '@open-wc/testing';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UmbVariantId } from '@umbraco-cms/backoffice/variant';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';
import { UmbDocumentWorkspaceContext } from './document-workspace.context.js';
import { TEST_MANIFESTS, UmbTestDocumentWorkspaceHostElement } from './document-workspace-context.test-utils.js';

const INVARIANT_DOCUMENT_ID = 'variant-documents-invariant-document-id';
const VARIANT_DOCUMENT_ID = 'variant-documents-variant-document-id';
const SEGMENT_VARIANT_DOCUMENT_ID = 'variant-documents-segment-variant-document-id';
const INVARIANT_WITH_CULTURE_VARIANT_COMPOSITION_DOCUMENT_ID =
	'variant-documents-invariant-with-variant-composition-document-id';
const INVARIANT_WITH_SEGMENT_VARIANT_COMPOSITION_DOCUMENT_ID =
	'variant-documents-invariant-with-segment-variant-composition-document-id';

describe('UmbDocumentWorkspaceContext', () => {
	let hostElement: UmbTestDocumentWorkspaceHostElement;
	let context: UmbDocumentWorkspaceContext;

	beforeAll(() => {
		umbExtensionsRegistry.registerMany(TEST_MANIFESTS);
	});

	afterAll(() => {
		umbExtensionsRegistry.unregisterMany(TEST_MANIFESTS.map((m) => m.alias));
	});

	beforeEach(async () => {
		await useMockSet('documents');
		hostElement = new UmbTestDocumentWorkspaceHostElement();
		document.body.appendChild(hostElement);
		await hostElement.init();
		context = new UmbDocumentWorkspaceContext(hostElement);
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	describe('getPropertyValue', () => {
		describe('invariant document', () => {
			beforeEach(async () => {
				await context.load(INVARIANT_DOCUMENT_ID);
			});

			it('returns the invariant property value', () => {
				expect(context.getPropertyValue('text')).to.equal('This is the invariant text value.');
			});

			it('returns undefined for an unknown alias', () => {
				expect(context.getPropertyValue('nonExistent')).to.be.undefined;
			});
		});

		describe('culture variant document', () => {
			beforeEach(async () => {
				await context.load(VARIANT_DOCUMENT_ID);
			});

			it('returns the invariant property value without a variantId', () => {
				expect(context.getPropertyValue('text')).to.equal('This invariant text is shared across all cultures.');
			});

			it('returns the en-US variant property value', () => {
				const variantId = UmbVariantId.Create({ culture: 'en-US', segment: null });
				expect(context.getPropertyValue('variantText', variantId)).to.equal('This is the English variant text.');
			});

			it('returns the da variant property value', () => {
				const variantId = UmbVariantId.Create({ culture: 'da', segment: null });
				expect(context.getPropertyValue('variantText', variantId)).to.equal('Dette er den danske varianttekst.');
			});

			it('returns undefined for a culture-variant property when called without a variantId', () => {
				expect(context.getPropertyValue('variantText')).to.be.undefined;
			});

			it('returns undefined for an unknown alias', () => {
				expect(context.getPropertyValue('nonExistent')).to.be.undefined;
			});
		});

		describe('segment variant document', () => {
			beforeEach(async () => {
				await context.load(SEGMENT_VARIANT_DOCUMENT_ID);
			});

			it('returns the invariant property value without a variantId', () => {
				expect(context.getPropertyValue('text')).to.equal('This invariant text is shared across all segments.');
			});

			it('returns the default-segment property value without a variantId', () => {
				expect(context.getPropertyValue('segmentText')).to.equal('This is the default segment text.');
			});

			it('returns the s1 segment property value', () => {
				const s1 = UmbVariantId.Create({ culture: null, segment: 's1' });
				expect(context.getPropertyValue('segmentText', s1)).to.equal('This is the segment 1 text.');
			});

			it('returns undefined for an unknown alias', () => {
				expect(context.getPropertyValue('nonExistent')).to.be.undefined;
			});
		});
	});

	describe('setPropertyValue', () => {
		describe('invariant document', () => {
			beforeEach(async () => {
				await context.load(INVARIANT_DOCUMENT_ID);
			});

			it('updates the invariant property value', async () => {
				await context.setPropertyValue('text', 'Updated text value');
				expect(context.getPropertyValue('text')).to.equal('Updated text value');
			});

			it('throws for an unknown property alias', async () => {
				let error: Error | undefined;
				try {
					await context.setPropertyValue('nonExistent', 'some value');
				} catch (e) {
					error = e as Error;
				}
				expect(error?.message).to.equal('Property alias "nonExistent" not found.');
			});

			it('leaves the values observable functional after throwing for an unknown alias', async () => {
				try {
					await context.setPropertyValue('nonExistent', 'value');
				} catch (e) {
					// expected throw
				}
				const emissions: Array<unknown> = [];
				const sub = context.values.subscribe((v) => emissions.push(v));
				await context.setPropertyValue('text', 'probe after error');
				expect(emissions.length).to.be.greaterThan(1);
				sub.unsubscribe();
			});
		});

		describe('culture variant document', () => {
			beforeEach(async () => {
				await context.load(VARIANT_DOCUMENT_ID);
			});

			it('updates the en-US variant property value', async () => {
				const variantId = UmbVariantId.Create({ culture: 'en-US', segment: null });
				await context.setPropertyValue('variantText', 'Updated en-US text', variantId);
				expect(context.getPropertyValue('variantText', variantId)).to.equal('Updated en-US text');
			});

			it('does not affect other culture variants when updating one', async () => {
				const enUs = UmbVariantId.Create({ culture: 'en-US', segment: null });
				const da = UmbVariantId.Create({ culture: 'da', segment: null });
				await context.setPropertyValue('variantText', 'Updated en-US text', enUs);
				expect(context.getPropertyValue('variantText', da)).to.equal('Dette er den danske varianttekst.');
			});

			it('updates the invariant property value without a variantId', async () => {
				await context.setPropertyValue('text', 'Updated shared text');
				expect(context.getPropertyValue('text')).to.equal('Updated shared text');
			});

			it('does not create a phantom invariant entry when setting a culture-variant property without a variantId', async () => {
				try {
					await context.setPropertyValue('variantText', 'phantom value');
				} catch (e) {
					// expected: culture-variant property requires a variantId
				}
				const values = context.getValues();
				expect(values).to.be.an('array').with.lengthOf(3);
			});
		});

		describe('segment variant document', () => {
			beforeEach(async () => {
				await context.load(SEGMENT_VARIANT_DOCUMENT_ID);
			});

			it('updates the default-segment property value', async () => {
				await context.setPropertyValue('segmentText', 'Updated default segment text');
				expect(context.getPropertyValue('segmentText')).to.equal('Updated default segment text');
			});

			it('updates the s1 segment property value', async () => {
				const s1 = UmbVariantId.Create({ culture: null, segment: 's1' });
				await context.setPropertyValue('segmentText', 'Updated segment 1 text', s1);
				expect(context.getPropertyValue('segmentText', s1)).to.equal('Updated segment 1 text');
			});

			it('does not affect other segments when updating one', async () => {
				const s1 = UmbVariantId.Create({ culture: null, segment: 's1' });
				await context.setPropertyValue('segmentText', 'Updated segment 1 text', s1);
				expect(context.getPropertyValue('segmentText')).to.equal('This is the default segment text.');
			});

			it('updates the invariant property value without a variantId', async () => {
				await context.setPropertyValue('text', 'Updated shared text');
				expect(context.getPropertyValue('text')).to.equal('Updated shared text');
			});
		});

		describe('invariant document with a culture-variant composition property', () => {
			beforeEach(async () => {
				await context.load(INVARIANT_WITH_CULTURE_VARIANT_COMPOSITION_DOCUMENT_ID);
			});

			it('updates the culture-variant composition property as invariant when the document is invariant', async () => {
				await context.setPropertyValue('compositionCultureVariantText', 'Updated composition value');
				expect(context.getPropertyValue('compositionCultureVariantText')).to.equal('Updated composition value');
			});

			it('stores the value with a culture- and segment-invariant variantId', async () => {
				await context.setPropertyValue('compositionCultureVariantText', 'Updated composition value');
				const entry = context.getValues()?.find((v) => v.alias === 'compositionCultureVariantText');
				expect(entry?.culture).to.be.null;
				expect(entry?.segment).to.be.null;
			});
		});

		describe('invariant document with a segment-variant composition property', () => {
			beforeEach(async () => {
				await context.load(INVARIANT_WITH_SEGMENT_VARIANT_COMPOSITION_DOCUMENT_ID);
			});

			it('updates the segment-variant composition property using the default segment', async () => {
				await context.setPropertyValue('compositionSegmentText', 'Updated default segment value');
				expect(context.getPropertyValue('compositionSegmentText')).to.equal('Updated default segment value');
			});

			it('stores the default-segment value with null culture and null segment', async () => {
				await context.setPropertyValue('compositionSegmentText', 'Updated default segment value');
				const entry = context.getValues()?.find((v) => v.alias === 'compositionSegmentText' && v.segment === null);
				expect(entry?.culture).to.be.null;
				expect(entry?.segment).to.be.null;
			});

			it('updates a named-segment value without affecting the default segment', async () => {
				const s1 = UmbVariantId.Create({ culture: null, segment: 's1' });
				await context.setPropertyValue('compositionSegmentText', 'Updated segment 1 value', s1);
				expect(context.getPropertyValue('compositionSegmentText', s1)).to.equal('Updated segment 1 value');
				expect(context.getPropertyValue('compositionSegmentText')).to.equal(
					'Initial composition segment text (default segment).',
				);
			});
		});
	});

	describe('getValues', () => {
		it('returns undefined when no data is loaded', () => {
			expect(context.getValues()).to.be.undefined;
		});

		it('returns all values after loading an invariant document', async () => {
			await context.load(INVARIANT_DOCUMENT_ID);
			const values = context.getValues();
			expect(values).to.be.an('array').with.lengthOf(1);
			expect(values![0].alias).to.equal('text');
		});

		it('returns all values across all variants after loading a variant document', async () => {
			await context.load(VARIANT_DOCUMENT_ID);
			const values = context.getValues();
			expect(values).to.be.an('array').with.lengthOf(3);
		});

		it('reflects updates after setPropertyValue', async () => {
			await context.load(INVARIANT_DOCUMENT_ID);
			await context.setPropertyValue('text', 'Updated');
			const values = context.getValues();
			expect(values?.find((v) => v.alias === 'text')?.value).to.equal('Updated');
		});
	});

	describe('values observable', () => {
		it('emits the values array on subscribe after load', async () => {
			await context.load(INVARIANT_DOCUMENT_ID);
			let emitted: unknown;
			const sub = context.values.subscribe((v) => (emitted = v));
			expect(emitted).to.be.an('array').with.lengthOf(1);
			sub.unsubscribe();
		});

		it('emits updated values after setPropertyValue', async () => {
			await context.load(INVARIANT_DOCUMENT_ID);
			const emissions: unknown[] = [];
			const sub = context.values.subscribe((v) => emissions.push(v));

			await context.setPropertyValue('text', 'Changed value');

			const last = emissions.at(-1) as Array<{ alias: string; value: unknown }>;
			expect(last?.find((v) => v.alias === 'text')?.value).to.equal('Changed value');
			sub.unsubscribe();
		});
	});

	describe('propertyValueByAlias', () => {
		describe('before load', () => {
			it('returns an observable that emits undefined when no document is loaded', async () => {
				const obs = await context.propertyValueByAlias<string>('text');
				let emitted: string | undefined = 'sentinel';
				const sub = obs!.subscribe((v) => (emitted = v));
				expect(emitted).to.be.undefined;
				sub.unsubscribe();
			});
		});

		describe('invariant document', () => {
			beforeEach(async () => {
				await context.load(INVARIANT_DOCUMENT_ID);
			});

			it('returns an observable that emits the current value', async () => {
				const obs = await context.propertyValueByAlias<string>('text');
				let emitted: string | undefined;
				const sub = obs!.subscribe((v) => (emitted = v));
				expect(emitted).to.equal('This is the invariant text value.');
				sub.unsubscribe();
			});

			it('returns an observable that emits undefined for an unknown alias', async () => {
				const obs = await context.propertyValueByAlias<string>('nonExistent');
				let emitted: string | undefined = 'sentinel';
				const sub = obs!.subscribe((v) => (emitted = v));
				expect(emitted).to.be.undefined;
				sub.unsubscribe();
			});

			it('emits updated value after setPropertyValue', async () => {
				const obs = await context.propertyValueByAlias<string>('text');
				const emissions: Array<string | undefined> = [];
				const sub = obs!.subscribe((v) => emissions.push(v));

				await context.setPropertyValue('text', 'Live update');

				expect(emissions.at(-1)).to.equal('Live update');
				sub.unsubscribe();
			});
		});

		describe('culture variant document', () => {
			beforeEach(async () => {
				await context.load(VARIANT_DOCUMENT_ID);
			});

			it('returns an observable filtered by the en-US variantId', async () => {
				const variantId = UmbVariantId.Create({ culture: 'en-US', segment: null });
				const obs = await context.propertyValueByAlias<string>('variantText', variantId);
				let emitted: string | undefined;
				const sub = obs!.subscribe((v) => (emitted = v));
				expect(emitted).to.equal('This is the English variant text.');
				sub.unsubscribe();
			});

			it('returns an observable filtered by the da variantId', async () => {
				const variantId = UmbVariantId.Create({ culture: 'da', segment: null });
				const obs = await context.propertyValueByAlias<string>('variantText', variantId);
				let emitted: string | undefined;
				const sub = obs!.subscribe((v) => (emitted = v));
				expect(emitted).to.equal('Dette er den danske varianttekst.');
				sub.unsubscribe();
			});

			it('returns undefined for a variant property when no variantId is given (invariant-only fallback)', async () => {
				const obs = await context.propertyValueByAlias<string>('variantText');
				let emitted: string | undefined = 'sentinel';
				const sub = obs!.subscribe((v) => (emitted = v));
				expect(emitted).to.be.undefined;
				sub.unsubscribe();
			});
		});

		describe('segment variant document', () => {
			beforeEach(async () => {
				await context.load(SEGMENT_VARIANT_DOCUMENT_ID);
			});

			it('returns an observable filtered by the default segment', async () => {
				const obs = await context.propertyValueByAlias<string>('segmentText');
				let emitted: string | undefined;
				const sub = obs!.subscribe((v) => (emitted = v));
				expect(emitted).to.equal('This is the default segment text.');
				sub.unsubscribe();
			});

			it('returns an observable filtered by the s1 segment', async () => {
				const s1 = UmbVariantId.Create({ culture: null, segment: 's1' });
				const obs = await context.propertyValueByAlias<string>('segmentText', s1);
				let emitted: string | undefined;
				const sub = obs!.subscribe((v) => (emitted = v));
				expect(emitted).to.equal('This is the segment 1 text.');
				sub.unsubscribe();
			});
		});
	});

	describe('initiatePropertyValueChange / finishPropertyValueChange', () => {
		beforeEach(async () => {
			await context.load(INVARIANT_DOCUMENT_ID);
		});

		it('suppresses values emissions while changes are initiated and flushes on finish', async () => {
			const emissions: unknown[] = [];
			const sub = context.values.subscribe((v) => emissions.push(v));
			const countAtStart = emissions.length;

			context.initiatePropertyValueChange();
			await context.setPropertyValue('text', 'Batched value');

			expect(emissions.length).to.equal(countAtStart);

			context.finishPropertyValueChange();

			expect(emissions.length).to.equal(countAtStart + 1);
			expect(context.getPropertyValue('text')).to.equal('Batched value');
			sub.unsubscribe();
		});

		it('emits once after finishPropertyValueChange', async () => {
			const emissions: unknown[] = [];
			const sub = context.values.subscribe((v) => emissions.push(v));
			const countAtStart = emissions.length;

			context.initiatePropertyValueChange();
			await context.setPropertyValue('text', 'Value 1');
			await context.setPropertyValue('text', 'Value 2');
			context.finishPropertyValueChange();

			expect(emissions.length).to.equal(countAtStart + 1);

			const last = emissions.at(-1) as Array<{ alias: string; value: unknown }>;
			expect(last?.find((v) => v.alias === 'text')?.value).to.equal('Value 2');
			sub.unsubscribe();
		});

		it('supports nested initiate/finish pairs', async () => {
			const emissions: unknown[] = [];
			const sub = context.values.subscribe((v) => emissions.push(v));
			const countAtStart = emissions.length;

			context.initiatePropertyValueChange();
			context.initiatePropertyValueChange();
			await context.setPropertyValue('text', 'Nested value');

			context.finishPropertyValueChange();
			expect(emissions.length).to.equal(countAtStart); // still locked

			context.finishPropertyValueChange();
			expect(emissions.length).to.equal(countAtStart + 1); // now emits
			sub.unsubscribe();
		});
	});
});
