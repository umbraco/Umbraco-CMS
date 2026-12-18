import type { UmbMockDocumentModel } from '../../mock-data-set.types.js';
import { CULTURES, mbcsElementUdi, mbcsId } from './ids.js';
import { LANGUAGE_BY_CULTURE, type UmbMbcsLanguage, type UmbMbcsText } from './localized-text.js';

export type UmbMbcsValue = UmbMockDocumentModel['values'][number];

let pickerItemCounter = 0;
let blockCounter = 0;
let layoutCounter = 0;

const invariant = (editorAlias: string, alias: string, value: unknown): Array<UmbMbcsValue> => [
	{ editorAlias, alias, culture: null, segment: null, value },
];

const varying = (
	editorAlias: string,
	alias: string,
	valueFor: (language: UmbMbcsLanguage) => unknown,
): Array<UmbMbcsValue> =>
	CULTURES.map((culture) => ({
		editorAlias,
		alias,
		culture,
		segment: null,
		value: valueFor(LANGUAGE_BY_CULTURE[culture]),
	}));

export const textValue = (alias: string, value: UmbMbcsText) =>
	varying('Umbraco.TextBox', alias, (language) => value[language]);

export const textareaValue = (alias: string, value: UmbMbcsText) =>
	varying('Umbraco.TextArea', alias, (language) => value[language]);

export const escapeMarkup = (text: string) => text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');

export const rteInlineBlockTag = (key: string) =>
	`<umb-rte-block-inline data-content-key="${key}"></umb-rte-block-inline>`;

/**
 * @param alias The property alias.
 * @param markup The markup, or a function that receives the keys of the given blocks so it can place them.
 * @param blocks Blocks to embed in the rich text. They are shared by every culture, so each culture's markup places
 * the same keys.
 */
export const richTextValue = (
	alias: string,
	markup: UmbMbcsText | ((blockKeys: Array<string>, language: UmbMbcsLanguage) => string),
	blocks: Array<UmbMbcsBlock> = [],
) => {
	const instances = blocks.map(withKeys);
	const blockKeys = instances.map((block) => block.key);

	return varying('Umbraco.RichText', alias, (language) => ({
		markup: typeof markup === 'function' ? markup(blockKeys, language) : markup[language],
		blocks: {
			layout: instances.length
				? {
						'Umbraco.RichText': instances.map((block) => ({
							contentUdi: mbcsElementUdi(block.key),
							settingsUdi: null,
							contentKey: block.key,
							settingsKey: null,
							key: block.key,
						})),
					}
				: {},
			contentData: instances.map(toContentData),
			settingsData: [],
			expose: toExposeEntries(instances),
		},
	}));
};

export const invariantTextValue = (alias: string, value: string) => invariant('Umbraco.TextBox', alias, value);

export const invariantTextareaValue = (alias: string, value: string) => invariant('Umbraco.TextArea', alias, value);

export const toggleValue = (alias: string, value: boolean) => invariant('Umbraco.TrueFalse', alias, value);

export const decimalValue = (alias: string, value: number) => invariant('Umbraco.Decimal', alias, value);

export const integerValue = (alias: string, value: number) => invariant('Umbraco.Integer', alias, value);

export const dropdownValue = (alias: string, item: string) => invariant('Umbraco.DropDown.Flexible', alias, [item]);

export const dateValue = (alias: string, value: string) => invariant('Umbraco.DateTime', alias, value);

export const tagsValue = (alias: string, tags: Array<string>) => invariant('Umbraco.Tags', alias, tags);

export const checkboxListValue = (alias: string, items: Array<string>) =>
	invariant('Umbraco.CheckBoxList', alias, items);

export const documentPickerValue = (alias: string, documentIds: Array<string>) =>
	invariant(
		'Umbraco.MultiNodeTreePicker',
		alias,
		documentIds.map((unique) => ({ type: 'document', unique })),
	);

export const elementPickerValue = (alias: string, elementIds: Array<string>) =>
	invariant('Umbraco.ElementPicker', alias, elementIds);

export const libraryBlock = (elementTypeId: string, libraryElementId: string, columnSpan = 12): UmbMbcsBlock => ({
	elementTypeId,
	columnSpan,
	libraryElementId,
});

export const mediaPickerValue = (alias: string, mediaId: string) =>
	invariant('Umbraco.MediaPicker3', alias, [
		{
			key: mbcsId('pickerItem', ++pickerItemCounter),
			mediaKey: mediaId,
			mediaTypeAlias: '',
			crops: [],
			focalPoint: null,
		},
	]);

export const documentLinkValue = (alias: string, documentId: string, name: string) =>
	invariant('Umbraco.MultiUrlPicker', alias, [
		{ type: 'document', unique: documentId, name, target: null, queryString: null },
	]);

type UmbMbcsBlockPropertyValue = {
	alias: string;
	editorAlias: string;
} & ({ value: unknown } | { valueFor: (language: UmbMbcsLanguage) => unknown });

export interface UmbMbcsBlock {
	elementTypeId: string;
	columnSpan: number;
	/** Set for a block that points at a library element instead of owning its content. */
	libraryElementId?: string;
	values?: Array<UmbMbcsBlockPropertyValue>;
	areas?: Array<{ key: string; items: Array<UmbMbcsBlock> }>;
}

interface UmbMbcsBlockInstance extends UmbMbcsBlock {
	key: string;
	areas?: Array<{ key: string; items: Array<UmbMbcsBlockInstance> }>;
}

const withKeys = (block: UmbMbcsBlock): UmbMbcsBlockInstance => ({
	...block,
	key: block.libraryElementId ?? mbcsId('block', ++blockCounter),
	areas: block.areas?.map((area) => ({ key: area.key, items: area.items.map(withKeys) })),
});

const toLayoutItem = (block: UmbMbcsBlockInstance): Record<string, unknown> => ({
	key: mbcsId('layout', ++layoutCounter),
	columnSpan: block.columnSpan,
	rowSpan: 1,
	areas: (block.areas ?? []).map((area) => ({ key: area.key, items: area.items.map(toLayoutItem) })),
	...(block.libraryElementId
		? { contentKey: block.key, settingsKey: null, isExternalContent: true }
		: {
				contentUdi: mbcsElementUdi(block.key),
				settingsUdi: null,
				contentKey: block.key,
				settingsKey: null,
			}),
});

const flatten = (block: UmbMbcsBlockInstance): Array<UmbMbcsBlockInstance> =>
	block.libraryElementId ? [] : [block, ...(block.areas ?? []).flatMap((area) => area.items.flatMap(flatten))];

/**
 * The Block Grid itself is invariant; text inside the blocks varies through the element types (block-level variation),
 * so every block is exposed in each culture, unless a block grid limits it with `exposedCultures`.
 */
const toContentData = (block: UmbMbcsBlockInstance) => ({
	contentTypeKey: block.elementTypeId,
	key: block.key,
	values: (block.values ?? []).flatMap(
		(property): Array<UmbMbcsValue> =>
			'valueFor' in property
				? CULTURES.map((culture) => ({
						editorAlias: property.editorAlias,
						alias: property.alias,
						culture,
						segment: null,
						value: property.valueFor(LANGUAGE_BY_CULTURE[culture]),
					}))
				: [
						{
							editorAlias: property.editorAlias,
							alias: property.alias,
							culture: null,
							segment: null,
							value: property.value,
						},
					],
	),
});

/** Sorted by culture, then content key: the order the block manager keeps exposes in. */
const toExposeEntries = (blocks: Array<UmbMbcsBlockInstance>, cultures: ReadonlyArray<string> = CULTURES) =>
	blocks
		.flatMap((block) => cultures.map((culture) => ({ contentKey: block.key, culture, segment: null })))
		.sort((a, b) => compareOrdinal(a.culture, b.culture) || compareOrdinal(a.contentKey, b.contentKey));

const compareOrdinal = (a: string, b: string) => (a === b ? 0 : a < b ? -1 : 1);

export const blockGridValue = (
	alias: string,
	blocks: Array<UmbMbcsBlock>,
	exposedCultures?: ReadonlyArray<string>,
): Array<UmbMbcsValue> => {
	const instances = blocks.map(withKeys);
	const all = instances.flatMap(flatten);

	return invariant('Umbraco.BlockGrid', alias, {
		contentData: all.map(toContentData),
		settingsData: [],
		expose: toExposeEntries(all, exposedCultures),
		layout: { 'Umbraco.BlockGrid': instances.map(toLayoutItem) },
	});
};

const toBlockListValue = (blocks: Array<UmbMbcsBlock>) => {
	const instances = blocks.map(withKeys);

	return {
		contentData: instances.map(toContentData),
		settingsData: [],
		expose: toExposeEntries(instances),
		layout: {
			'Umbraco.BlockList': instances.map((block) => ({
				contentUdi: mbcsElementUdi(block.key),
				settingsUdi: null,
				contentKey: block.key,
				settingsKey: null,
			})),
		},
	};
};

export const blockListValue = (alias: string, blocks: Array<UmbMbcsBlock>): Array<UmbMbcsValue> =>
	invariant('Umbraco.BlockList', alias, toBlockListValue(blocks));

/** A Block List nested as a property of another block. */
export const blockBlockList = (alias: string, blocks: Array<UmbMbcsBlock>): UmbMbcsBlockPropertyValue => ({
	alias,
	editorAlias: 'Umbraco.BlockList',
	value: toBlockListValue(blocks),
});

export const blockText = (alias: string, value: UmbMbcsText): UmbMbcsBlockPropertyValue => ({
	alias,
	editorAlias: 'Umbraco.TextBox',
	valueFor: (language) => value[language],
});

export const blockTextarea = (alias: string, value: UmbMbcsText): UmbMbcsBlockPropertyValue => ({
	alias,
	editorAlias: 'Umbraco.TextArea',
	valueFor: (language) => value[language],
});

export const blockRichText = (alias: string, markup: UmbMbcsText): UmbMbcsBlockPropertyValue => ({
	alias,
	editorAlias: 'Umbraco.RichText',
	valueFor: (language) => ({
		markup: markup[language],
		blocks: { layout: {}, contentData: [], settingsData: [], expose: [] },
	}),
});

export const blockMediaPicker = (alias: string, mediaId: string): UmbMbcsBlockPropertyValue => ({
	alias,
	editorAlias: 'Umbraco.MediaPicker3',
	value: [
		{
			key: mbcsId('pickerItem', ++pickerItemCounter),
			mediaKey: mediaId,
			mediaTypeAlias: '',
			crops: [],
			focalPoint: null,
		},
	],
});

export const blockDocumentPicker = (alias: string, documentId: string): UmbMbcsBlockPropertyValue => ({
	alias,
	editorAlias: 'Umbraco.MultiNodeTreePicker',
	value: [{ type: 'document', unique: documentId }],
});

export const blockDocumentLink = (alias: string, documentId: string, name: string): UmbMbcsBlockPropertyValue => ({
	alias,
	editorAlias: 'Umbraco.MultiUrlPicker',
	value: [{ type: 'document', unique: documentId, name, target: null, queryString: null }],
});
