import type { UmbMockDocumentModel } from '../../mock-data-set.types.js';
import { PublishableVariantStateModel } from '@umbraco-cms/backoffice/external/backend-api';
import { ARTICLE_TAGS_DA, littleOnesArticles, outdoorShopArticles, type UmbMbcsArticleRow } from './articles.data.js';
import {
	SITES,
	articleCategoryIndex,
	articleImageId,
	heroMediaId,
	logoMediaId,
	materialImageId,
	productCategoryIndex,
	productImageId,
	type UmbMbcsSiteCode,
} from './catalog.js';
import {
	blockBlockList,
	blockDocumentLink,
	blockListValue,
	blockDocumentPicker,
	blockGridValue,
	blockMediaPicker,
	blockRichText,
	blockText,
	blockTextarea,
	checkboxListValue,
	dateValue,
	decimalValue,
	documentPickerValue,
	dropdownValue,
	elementPickerValue,
	integerValue,
	invariantTextValue,
	libraryBlock,
	mediaPickerValue,
	richTextValue,
	escapeMarkup,
	rteInlineBlockTag,
	tagsValue,
	textValue,
	textareaValue,
	toggleValue,
	type UmbMbcsBlock,
	type UmbMbcsValue,
} from './document-values.js';
import {
	AREA_KEYS,
	CULTURES,
	CULTURE_DA,
	CULTURE_EN,
	DATA_TYPE_IDS,
	DOCUMENT_TYPE_IDS,
	ELEMENT_IDS,
	mbcsId,
} from './ids.js';
import { BABY_SIZES_TEASER, babySizesMarkup } from './article-bodies.js';
import { getMaterial, getProductMaterials, materialName, type UmbMbcsMaterial } from './materials.js';
import { localize, sameInAllLanguages, textFor, type UmbMbcsLanguage, type UmbMbcsText } from './localized-text.js';
import { getAboutUsCopy } from './about-us-copy.js';
import { getSustainabilityCopy } from './sustainability-copy.js';
import { getOurStoryCopy, type UmbMbcsOurStoryCopy } from './our-story-copy.js';
import { getPageCopy } from './page-copy.js';
import { getProductDocuments } from './product-documents.js';
import { PAGE_TEMPLATE_IDS } from './template.data.js';
import { littleOnesProducts, outdoorShopProducts, type UmbMbcsProductRow } from './products.data.js';
import { littleOnesStores, outdoorShopStores, type UmbMbcsStoreRow } from './stores.data.js';

const CREATE_DATE = '2026-01-15T10:00:00.000Z';
const DAY_IN_MS = 24 * 60 * 60 * 1000;

let variantCounter = 0;
let pageCounter = 0;

const rootId = (site: UmbMbcsSiteCode) => mbcsId('document', site === 'LO' ? 1 : 2);
const productsNodeId = (site: UmbMbcsSiteCode) => mbcsId('document', site === 'LO' ? 3 : 4);
const articlesNodeId = (site: UmbMbcsSiteCode) => mbcsId('document', site === 'LO' ? 5 : 6);
const storesNodeId = (site: UmbMbcsSiteCode) => mbcsId('document', site === 'LO' ? 7 : 8);
const productId = (site: UmbMbcsSiteCode, number: number) =>
	mbcsId('document', (site === 'LO' ? 10000 : 20000) + number);
const productDocumentId = (site: UmbMbcsSiteCode, productNumber: number, index: number) =>
	mbcsId('document', (site === 'LO' ? 100000 : 200000) + productNumber * 10 + index + 1);
const articleId = (site: UmbMbcsSiteCode, number: number) =>
	mbcsId('document', (site === 'LO' ? 30000 : 40000) + number);

const isoDate = (date: Date) => date.toISOString();

const truncate = (text: string, maxLength: number) =>
	text.length <= maxLength ? text : `${text.slice(0, maxLength - 1).trimEnd()}…`;

const splitTags = (tags: string) => tags.split(',').map((tag) => tag.trim());

interface UmbMbcsDocumentInit {
	id: string;
	parentId: string | null;
	documentTypeId: string;
	name: UmbMbcsText;
	values: Array<UmbMbcsValue>;
	updateDate: string;
	daState?: PublishableVariantStateModel;
	domains?: UmbMockDocumentModel['domains'];
}

const createDocument = (init: UmbMbcsDocumentInit): UmbMockDocumentModel => ({
	id: init.id,
	createDate: CREATE_DATE,
	parent: init.parentId ? { id: init.parentId } : null,
	documentType: { id: init.documentTypeId },
	noAccess: false,
	isProtected: false,
	isTrashed: false,
	template: PAGE_TEMPLATE_IDS[init.documentTypeId] ? { id: PAGE_TEMPLATE_IDS[init.documentTypeId] } : null,
	variants: CULTURES.map((culture) => {
		const state =
			culture === CULTURE_DA
				? (init.daState ?? PublishableVariantStateModel.PUBLISHED)
				: PublishableVariantStateModel.PUBLISHED;
		return {
			state,
			publishDate: state === PublishableVariantStateModel.PUBLISHED ? init.updateDate : null,
			culture,
			segment: null,
			name: textFor(init.name, culture),
			createDate: CREATE_DATE,
			updateDate: init.updateDate,
			id: mbcsId('variant', ++variantCounter),
			flags: [],
		};
	}),
	values: init.values,
	flags: [],
	...(init.domains ? { domains: init.domains } : {}),
});

const seoValues = (
	siteName: string,
	title: UmbMbcsText,
	description: UmbMbcsText,
	options: { ogImageId?: string; excludeFromSitemap?: boolean } = {},
): Array<UmbMbcsValue> => [
	...textValue(
		'metaTitle',
		localize((language) => truncate(`${title[language]} | ${siteName}`, 60)),
	),
	...textareaValue(
		'metaDescription',
		localize((language) => truncate(description[language], 160)),
	),
	...(options.ogImageId ? mediaPickerValue('ogImage', options.ogImageId) : []),
	...toggleValue('noIndex', false),
	...toggleValue('excludeFromSitemap', options.excludeFromSitemap ?? false),
];

// ---------------------------------------------------------------------------------------------------------------------
// Products
// ---------------------------------------------------------------------------------------------------------------------

const COLOURS: Array<UmbMbcsText> = [
	{ en: 'Natural white', da: 'Naturhvid' },
	{ en: 'Navy', da: 'Marineblå' },
	{ en: 'Sage green', da: 'Salviegrøn' },
	{ en: 'Dusty rose', da: 'Støvet rosa' },
	{ en: 'Charcoal', da: 'Koksgrå' },
	{ en: 'Mustard', da: 'Sennepsgul' },
	{ en: 'Forest green', da: 'Skovgrøn' },
	{ en: 'Sand', da: 'Sand' },
	{ en: 'Sky blue', da: 'Himmelblå' },
	{ en: 'Burgundy', da: 'Bordeaux' },
];

const MATERIALS: Array<[tag: string, material: string]> = [
	['Organic Cotton', 'Organic cotton'],
	['Merino', 'Merino wool'],
	['Cashmere', 'Cashmere'],
	['Alpaca', 'Alpaca blend'],
	['Wool', 'Wool'],
	['Bamboo', 'Bamboo viscose'],
	['Linen', 'Linen'],
	['Denim', 'Cotton denim'],
	['Leather', 'Leather'],
	['Suede', 'Suede'],
	['Fleece', 'Recycled polyester fleece'],
	['Silk', 'Silk'],
	['Corduroy', 'Cotton corduroy'],
	['Velour', 'Cotton velour'],
	['Muslin', 'Cotton muslin'],
	['Down', 'Recycled down'],
	['Waxed Cotton', 'Waxed cotton'],
	['Softshell', 'Recycled polyester softshell'],
	['Canvas', 'Cotton canvas'],
];

const BABY_SIZES = ['50', '56', '62', '68', '74', '80', '86', '92'];
const TODDLER_SIZES = ['86', '92', '98', '104', '110', '116'];
const BIG_KIDS_SIZES = ['122', '128', '134', '140', '146', '152'];
const KIDS_SIZES = ['92', '98', '104', '110', '116', '122', '128'];
const WOMEN_SIZES = ['XS', 'S', 'M', 'L', 'XL'];
const MEN_SIZES = ['S', 'M', 'L', 'XL', 'XXL'];
const UNISEX_SIZES = ['XS', 'S', 'M', 'L', 'XL', 'XXL'];

const SHOE_CATEGORY_INDEX = { LO: 8, GU: 8 } as const;
const ACCESSORY_CATEGORY_INDEX = { LO: 9, GU: 9 } as const;

const productMaterial = (tags: Array<string>) => {
	const match = MATERIALS.find(([tag]) => tags.some((candidate) => candidate.toLowerCase() === tag.toLowerCase()));
	return match?.[1] ?? 'Cotton jersey';
};

const productSizes = (site: UmbMbcsSiteCode, categoryIndex: number, tags: Array<string>) => {
	if (categoryIndex === SHOE_CATEGORY_INDEX[site] || categoryIndex === ACCESSORY_CATEGORY_INDEX[site]) return [];

	if (site === 'LO') {
		if (tags.includes('Baby') || tags.includes('Newborn')) return BABY_SIZES;
		if (tags.includes('Toddler')) return TODDLER_SIZES;
		if (tags.includes('Big Kids')) return BIG_KIDS_SIZES;
		return KIDS_SIZES;
	}

	if (tags.includes('Women')) return WOMEN_SIZES;
	if (tags.includes('Men')) return MEN_SIZES;
	return UNISEX_SIZES;
};

const SIZE_GUIDE_IDS: Record<UmbMbcsSiteCode, string> = {
	LO: ELEMENT_IDS.sizeGuideKids,
	GU: ELEMENT_IDS.sizeGuideOutdoor,
};

const PROMOTION_IDS: Record<UmbMbcsSiteCode, Array<string>> = {
	LO: [ELEMENT_IDS.backToSchool, ELEMENT_IDS.winterSale],
	GU: [ELEMENT_IDS.freeDeliveryWeekend],
};

const HERO_ELEMENT_IDS: Record<UmbMbcsSiteCode, string> = {
	LO: ELEMENT_IDS.littleOnesHero,
	GU: ELEMENT_IDS.outdoorShopHero,
};

const buildProducts = (
	site: UmbMbcsSiteCode,
	rows: Array<UmbMbcsProductRow>,
	parentId: string,
): Array<UmbMockDocumentModel> =>
	rows.flatMap(([sku, name, tagList, price], index) => {
		const number = index + 1;
		const tags = splitTags(tagList);
		const categoryIndex = productCategoryIndex(number);
		const colour = COLOURS[(number * 7) % COLOURS.length];
		const material = materialName(productMaterial(tags));
		const shop = site === 'LO' ? 'Little Ones' : 'The Outdoor Shop';
		const description: UmbMbcsText = {
			en: `${name.en} from ${shop}, made from ${material.en.toLowerCase()} and designed for everyday wear. Shown in ${colour.en.toLowerCase()}.`,
			da: `${name.da} fra ${shop}, lavet af ${material.da.toLowerCase()} og designet til hverdagsbrug. Vist i farven ${colour.da.toLowerCase()}.`,
		};

		const id = productId(site, number);
		const documents = getProductDocuments(site, categoryIndex, tags, name, number);
		const updateDate = isoDate(new Date(Date.UTC(2026, 5, 1) + number * DAY_IN_MS));

		const product = createDocument({
			id,
			parentId,
			documentTypeId: DOCUMENT_TYPE_IDS.product,
			name,
			updateDate,
			daState: number % 17 === 0 ? PublishableVariantStateModel.DRAFT : PublishableVariantStateModel.PUBLISHED,
			values: [
				...textareaValue('description', description),
				...mediaPickerValue('picture', productImageId(site, categoryIndex)),
				...decimalValue('price', price),
				...invariantTextValue('sku', sku),
				...tagsValue('tags', tags),
				...blockListValue('materials', getProductMaterials(site, categoryIndex, tags, number).map(materialBlock)),
				...elementPickerValue('sizeGuide', [SIZE_GUIDE_IDS[site]]),
				...checkboxListValue('sizes', productSizes(site, categoryIndex, tags)),
				...textValue('colour', colour),
				...textValue('material', material),
				...toggleValue('inStock', number % 9 !== 0),
				...seoValues(SITES[site].name, name, description, { ogImageId: productImageId(site, categoryIndex) }),
			],
		});

		const documentNodes = documents.map((productDocument, documentIndex) =>
			createDocument({
				id: productDocumentId(site, number, documentIndex),
				parentId: id,
				documentTypeId: DOCUMENT_TYPE_IDS.productDocument,
				name: productDocument.title,
				updateDate: `${productDocument.revisionDate}T10:00:00.000Z`,
				daState: productDocument.isDraft ? PublishableVariantStateModel.DRAFT : PublishableVariantStateModel.PUBLISHED,
				values: [
					...dropdownValue('documentCategory', productDocument.category),
					...textareaValue('summary', productDocument.summary),
					...tagsValue('languages', productDocument.languages),
					...invariantTextValue('version', productDocument.version),
					...integerValue('pageCount', productDocument.pageCount),
					...dateValue('revisionDate', productDocument.revisionDate),
					...toggleValue('showOnProductPage', productDocument.showOnProductPage),
				],
			}),
		);

		return [product, ...documentNodes];
	});

// ---------------------------------------------------------------------------------------------------------------------
// Articles
// ---------------------------------------------------------------------------------------------------------------------

const AUTHORS: Record<UmbMbcsSiteCode, Array<string>> = {
	LO: ['Maja Nielsen', 'Jonas Kristensen', 'Sofie Lund', 'Emil Holm', 'Line Bach'],
	GU: ['Anders Vinther', 'Camilla Dahl', 'Mikkel Skov', 'Freja Winther', 'Jesper Toft'],
};

const relatedProductNumbers = (
	site: UmbMbcsSiteCode,
	productRows: Array<UmbMbcsProductRow>,
	articleTags: Array<string>,
	articleNumber: number,
) => {
	const wanted = new Set(articleTags.map((tag) => tag.toLowerCase()));
	return productRows
		.map((row, index) => ({
			number: index + 1,
			score: splitTags(row[2]).filter((tag) => wanted.has(tag.toLowerCase())).length,
		}))
		.sort(
			(a, b) =>
				b.score - a.score ||
				((a.number + articleNumber) % productRows.length) - ((b.number + articleNumber) % productRows.length),
		)
		.slice(0, 3)
		.map((candidate) => candidate.number);
};

const RELATED_PRODUCT_LABEL: UmbMbcsText = { en: 'Related product', da: 'Relateret produkt' };

const CUSTOM_ARTICLES: Record<
	string,
	{
		teaser: UmbMbcsText;
		markup: (blockKeys: Array<string>, language: UmbMbcsLanguage) => string;
		blocks: () => Array<UmbMbcsBlock>;
	}
> = {
	'LO:2': {
		teaser: BABY_SIZES_TEASER,
		markup: babySizesMarkup,
		blocks: () => [
			productTeaser('LO', 1, RELATED_PRODUCT_LABEL),
			productTeaser('LO', 11, { en: 'Go Basic', da: 'Gode basisvarer' }),
		],
	},
};

const articleTagDa = (tag: string) => {
	const translation = ARTICLE_TAGS_DA[tag];
	if (!translation) throw new Error(`Missing Danish translation for the article tag "${tag}".`);
	return translation;
};

const materialBlock = ({ name, imageKey }: UmbMbcsMaterial): UmbMbcsBlock => ({
	elementTypeId: DOCUMENT_TYPE_IDS.productMaterial,
	columnSpan: 12,
	values: [blockText('material', name), blockMediaPicker('image', materialImageId(imageKey))],
});

const buildArticles = (
	site: UmbMbcsSiteCode,
	rows: Array<UmbMbcsArticleRow>,
	productRows: Array<UmbMbcsProductRow>,
	parentId: string,
): Array<UmbMockDocumentModel> =>
	rows.map(([, title, tagList], index) => {
		const number = index + 1;
		const tags = splitTags(tagList);
		const siteName = SITES[site].name;
		const publishDate = new Date(Date.UTC(2026, 8, 1) - number * 3 * DAY_IN_MS);
		const custom = CUSTOM_ARTICLES[`${site}:${number}`];
		const tagsDa = tags.map(articleTagDa);
		const teaser: UmbMbcsText = custom?.teaser ?? {
			en: `${title.en}: practical advice from the team at ${siteName} on ${tags.slice(0, 2).join(' and ').toLowerCase()}.`,
			da: `${title.da}: praktiske råd fra holdet hos ${siteName} om ${tagsDa.slice(0, 2).join(' og ')}.`,
		};
		const relatedNumbers = relatedProductNumbers(site, productRows, tags, number);
		const defaultMarkup = ([teaserKey]: Array<string>, language: UmbMbcsLanguage) =>
			[
				`<h2>${escapeMarkup(title[language])}</h2>`,
				`<p>${escapeMarkup(teaser[language])}</p>`,
				`<p>${rteInlineBlockTag(teaserKey)}</p>`,
				language === 'da'
					? `<p>Denne guide handler om ${escapeMarkup(tagsDa.join(', '))}, med råd, du kan bruge med det samme.</p>`
					: `<p>This guide covers ${tags.join(', ').toLowerCase()}, with tips you can put to use straight away.</p>`,
				language === 'da'
					? '<ul><li><p>Start med det, du allerede har</p></li><li><p>Vælg kvalitet frem for kvantitet</p></li><li><p>Pas godt på dit tøj, så det holder</p></li></ul>'
					: '<ul><li><p>Start with what you already own</p></li><li><p>Choose quality over quantity</p></li><li><p>Look after your clothes so they last</p></li></ul>',
			].join('');
		const heroImageId = articleImageId(site, articleCategoryIndex(number));

		return createDocument({
			id: articleId(site, number),
			parentId,
			documentTypeId: DOCUMENT_TYPE_IDS.article,
			name: title,
			updateDate: isoDate(publishDate),
			values: [
				...textareaValue('teaser', teaser),
				...mediaPickerValue('heroImage', heroImageId),
				...richTextValue(
					'text',
					custom?.markup ?? defaultMarkup,
					custom?.blocks() ?? [productTeaser(site, relatedNumbers[0], RELATED_PRODUCT_LABEL)],
				),
				...textValue('author', sameInAllLanguages(AUTHORS[site][number % AUTHORS[site].length])),
				...dateValue('publishDate', isoDate(publishDate).slice(0, 10)),
				...tagsValue('tags', tags),
				...documentPickerValue(
					'relatedProducts',
					relatedNumbers.map((relatedNumber) => productId(site, relatedNumber)),
				),
				...seoValues(siteName, title, teaser, { ogImageId: heroImageId }),
			],
		});
	});

const buildStores = (
	site: UmbMbcsSiteCode,
	rows: Array<UmbMbcsStoreRow>,
	parentId: string,
): Array<UmbMockDocumentModel> =>
	rows.map(([name, address, phone], index) => {
		const siteName = SITES[site].name;
		const description: UmbMbcsText = { en: `Visit ${siteName} in ${name.en}.`, da: `Besøg ${siteName} i ${name.da}.` };

		return createDocument({
			id: mbcsId('document', (site === 'LO' ? 50000 : 60000) + index + 1),
			parentId,
			documentTypeId: DOCUMENT_TYPE_IDS.store,
			name,
			updateDate: '2026-09-01T10:00:00.000Z',
			values: [
				...textareaValue('address', sameInAllLanguages(address)),
				...invariantTextValue('phone', phone),
				...textareaValue('openingHours', {
					en: 'Mon–Fri 10:00–18:00, Sat 10:00–16:00, Sun closed',
					da: 'Man–fre 10.00–18.00, lør 10.00–16.00, søn lukket',
				}),
				...seoValues(
					siteName,
					localize((language) => `${siteName} ${name[language]}`),
					description,
				),
			],
		});
	});

// ---------------------------------------------------------------------------------------------------------------------
// Pages
// ---------------------------------------------------------------------------------------------------------------------

const PAGE_NAMES_DA: Record<string, string> = {
	Products: 'Produkter',
	Articles: 'Artikler',
	Stores: 'Butikker',
	'New Customer': 'Ny kunde',
	'Baby (0–2 years)': 'Baby (0–2 år)',
	'Toddler (2–6 years)': 'Småbørn (2–6 år)',
	'Big Kids (6–12 years)': 'Store børn (6–12 år)',
	Women: 'Dame',
	Men: 'Herre',
	Unisex: 'Unisex',
	Sale: 'Udsalg',
	'Up to 50% Off': 'Op til 50 % rabat',
	'Last Sizes': 'Sidste størrelser',
	Outlet: 'Outlet',
	Lookbook: 'Lookbook',
	'Autumn/Winter 2026': 'Efterår/vinter 2026',
	'Workwear Edit': 'Arbejdstøj',
	'Weekend Outdoors': 'Weekend i det fri',
	Guides: 'Guides',
	'Gift Guide': 'Gaveguide',
	'Baby Shower Gifts': 'Gaver til babyshower',
	'Birthday Gifts': 'Fødselsdagsgaver',
	'Christmas Gifts': 'Julegaver',
	'Gift Cards': 'Gavekort',
	'Size Guide': 'Størrelsesguide',
	'Baby Sizes (50–92 cm)': 'Babystørrelser (50–92 cm)',
	'Kids Sizes (98–152 cm)': 'Børnestørrelser (98–152 cm)',
	'Shoe Sizes (EU 18–38)': 'Skostørrelser (EU 18–38)',
	"Women's Sizes (EU 32–48)": 'Damestørrelser (EU 32–48)',
	"Men's Sizes (EU 44–58)": 'Herrestørrelser (EU 44–58)',
	'Shoe Sizes (EU 36–47)': 'Skostørrelser (EU 36–47)',
	'Repair Service': 'Reparationsservice',
	'Book a Repair': 'Book en reparation',
	'Care Instructions': 'Plejeanvisninger',
	'Lifetime Guarantee': 'Livstidsgaranti',
	'Customer Service': 'Kundeservice',
	'Shipping & Delivery': 'Fragt og levering',
	'Returns & Exchanges': 'Returnering og ombytning',
	'Payment Options': 'Betalingsmuligheder',
	FAQ: 'Ofte stillede spørgsmål',
	'Contact Us': 'Kontakt os',
	'About Us': 'Om os',
	'Our Story': 'Vores historie',
	Sustainability: 'Bæredygtighed',
	Careers: 'Job',
	Press: 'Presse',
	'My Account': 'Min konto',
	'Order History': 'Ordrehistorik',
	Wishlist: 'Ønskeliste',
	Addresses: 'Adresser',
	'Newsletter Preferences': 'Indstillinger for nyhedsbrev',
	Basket: 'Kurv',
	Checkout: 'Kassen',
	'Order Confirmation': 'Ordrebekræftelse',
	Legal: 'Juridisk',
	'Terms & Conditions': 'Handelsbetingelser',
	'Privacy Policy (GDPR)': 'Privatlivspolitik (GDPR)',
	'Cookie Policy': 'Cookiepolitik',
};

/** The English name doubles as the key that page copy and page blocks are looked up by. */
const pageName = (en: string): UmbMbcsText => {
	const da = PAGE_NAMES_DA[en];
	if (!da) throw new Error(`Missing Danish name for the page "${en}".`);
	return { en, da };
};

interface UmbMbcsPage {
	name: UmbMbcsText;
	kind?: 'products' | 'articles' | 'stores';
	hidden?: boolean;
	children?: Array<UmbMbcsPage>;
}

const page = (name: string, children?: Array<UmbMbcsPage>, hidden = false): UmbMbcsPage => ({
	name: pageName(name),
	children,
	hidden,
});
const products = (): UmbMbcsPage => ({ name: pageName('Products'), kind: 'products' });
const articles = (): UmbMbcsPage => ({ name: pageName('Articles'), kind: 'articles' });
const stores = (): UmbMbcsPage => ({ name: pageName('Stores'), kind: 'stores' });

const LITTLE_ONES_PAGES: Array<UmbMbcsPage> = [
	products(),
	articles(),
	stores(),
	page('New Customer', [page('Baby (0–2 years)'), page('Toddler (2–6 years)'), page('Big Kids (6–12 years)')]),
	page('Sale', [page('Up to 50% Off'), page('Last Sizes')]),
	page('Guides', [
		page('Gift Guide', [
			page('Baby Shower Gifts'),
			page('Birthday Gifts'),
			page('Christmas Gifts'),
			page('Gift Cards'),
		]),
		page('Size Guide', [page('Baby Sizes (50–92 cm)'), page('Kids Sizes (98–152 cm)'), page('Shoe Sizes (EU 18–38)')]),
	]),
	page('Customer Service', [
		page('Shipping & Delivery'),
		page('Returns & Exchanges'),
		page('Payment Options'),
		page('FAQ'),
		page('Contact Us'),
	]),
	page('About Us', [page('Our Story'), page('Sustainability'), page('Careers')]),
	page('My Account', [page('Order History'), page('Wishlist'), page('Addresses')], true),
	page('Basket', [page('Checkout', [page('Order Confirmation')])], true),
	page('Legal', [page('Terms & Conditions'), page('Privacy Policy (GDPR)'), page('Cookie Policy')], true),
];

const OUTDOOR_SHOP_PAGES: Array<UmbMbcsPage> = [
	products(),
	articles(),
	stores(),
	page('New Customer', [page('Women'), page('Men'), page('Unisex')]),
	page('Sale', [page('Up to 50% Off'), page('Outlet')]),
	page('Lookbook', [page('Autumn/Winter 2026'), page('Workwear Edit'), page('Weekend Outdoors')]),
	page('Guides', [
		page('Size Guide', [
			page("Women's Sizes (EU 32–48)"),
			page("Men's Sizes (EU 44–58)"),
			page('Shoe Sizes (EU 36–47)'),
		]),
	]),
	page('Repair Service', [page('Book a Repair'), page('Care Instructions'), page('Lifetime Guarantee')]),
	page('Customer Service', [
		page('Shipping & Delivery'),
		page('Returns & Exchanges'),
		page('Payment Options'),
		page('Gift Cards'),
		page('FAQ'),
		page('Contact Us'),
	]),
	page('About Us', [page('Our Story'), page('Sustainability'), page('Careers'), page('Press')]),
	page(
		'My Account',
		[page('Order History'), page('Wishlist'), page('Addresses'), page('Newsletter Preferences')],
		true,
	),
	page('Basket', [page('Checkout', [page('Order Confirmation')])], true),
	page('Legal', [page('Terms & Conditions'), page('Privacy Policy (GDPR)'), page('Cookie Policy')], true),
];

const HOME_PRODUCT_NUMBERS = [1, 14, 23, 52];
const NEW_IN: UmbMbcsText = { en: 'New in', da: 'Nyhed' };
const CUSTOMER_FAVOURITE: UmbMbcsText = { en: 'Customer favourite', da: 'Kundefavorit' };
const STAFF_PICK: UmbMbcsText = { en: 'Staff pick', da: 'Personalets favorit' };
const BESTSELLER: UmbMbcsText = { en: 'Bestseller', da: 'Bestseller' };
const MADE_TO_LAST: UmbMbcsText = { en: 'Made to last', da: 'Lavet til at holde' };

const HOME_PRODUCT_LABELS = [NEW_IN, CUSTOMER_FAVOURITE, STAFF_PICK, BESTSELLER];
const HOME_ARTICLE_NUMBERS = [1, 21, 41];

const oneColumn = (items: Array<UmbMbcsBlock>): UmbMbcsBlock => ({
	elementTypeId: DOCUMENT_TYPE_IDS.oneColumnLayout,
	columnSpan: 12,
	areas: [{ key: AREA_KEYS.oneColumnMain, items }],
});

const TWO_COLUMN_AREA_SPAN = 6;

const fitToArea = (block: UmbMbcsBlock): UmbMbcsBlock => ({
	...block,
	columnSpan: Math.min(block.columnSpan, TWO_COLUMN_AREA_SPAN),
});

const twoColumn = (left: Array<UmbMbcsBlock>, right: Array<UmbMbcsBlock>): UmbMbcsBlock => ({
	elementTypeId: DOCUMENT_TYPE_IDS.twoColumnLayout,
	columnSpan: 12,
	areas: [
		{ key: AREA_KEYS.twoColumnLeft, items: left.map(fitToArea) },
		{ key: AREA_KEYS.twoColumnRight, items: right.map(fitToArea) },
	],
});

const heroBlock = (
	site: UmbMbcsSiteCode,
	headline: UmbMbcsText,
	subheadline: UmbMbcsText,
	imageId = heroMediaId(site),
): UmbMbcsBlock => ({
	elementTypeId: DOCUMENT_TYPE_IDS.heroBlock,
	columnSpan: 12,
	values: [
		blockText('headline', headline),
		blockTextarea('subheadline', subheadline),
		blockMediaPicker('image', imageId),
		blockDocumentLink('link', productsNodeId(site), 'Shop now'),
	],
});

const textBlock = (markup: UmbMbcsText, columnSpan = 12): UmbMbcsBlock => ({
	elementTypeId: DOCUMENT_TYPE_IDS.textBlock,
	columnSpan,
	values: [blockRichText('text', markup)],
});

const imageBlock = (mediaId: string, caption: UmbMbcsText): UmbMbcsBlock => ({
	elementTypeId: DOCUMENT_TYPE_IDS.imageBlock,
	columnSpan: 12,
	values: [blockMediaPicker('image', mediaId), blockText('caption', caption)],
});

const productTeaser = (site: UmbMbcsSiteCode, number: number, label: UmbMbcsText): UmbMbcsBlock => ({
	elementTypeId: DOCUMENT_TYPE_IDS.productTeaserBlock,
	columnSpan: 3,
	values: [blockDocumentPicker('product', productId(site, number)), blockText('label', label)],
});

const articleTeaser = (site: UmbMbcsSiteCode, number: number): UmbMbcsBlock => ({
	elementTypeId: DOCUMENT_TYPE_IDS.articleTeaserBlock,
	columnSpan: 4,
	values: [blockDocumentPicker('article', articleId(site, number))],
});

const homeBlocks = (site: UmbMbcsSiteCode): Array<UmbMbcsBlock> => [
	libraryBlock(DOCUMENT_TYPE_IDS.heroBlock, HERO_ELEMENT_IDS[site]),
	oneColumn([
		textBlock({
			en: `<h2>Welcome to ${SITES[site].name}</h2><p>Browse our full range, read our guides and find something you will love.</p>`,
			da: `<h2>Velkommen til ${SITES[site].name}</h2><p>Se hele vores sortiment, læs vores guides, og find noget, du bliver glad for.</p>`,
		}),
	]),
	oneColumn(HOME_PRODUCT_NUMBERS.map((number, index) => productTeaser(site, number, HOME_PRODUCT_LABELS[index]))),
	twoColumn(
		[imageBlock(productImageId(site, 0), { en: 'Our latest arrivals', da: 'Vores seneste nyheder' })],
		[
			textBlock({
				en: '<h3>Made to last</h3><p>We design for everyday life and repair, re-use and recycle wherever we can.</p>',
				da: '<h3>Lavet til at holde</h3><p>Vi designer til hverdagen og reparerer, genbruger og genanvender, hvor vi kan.</p>',
			}),
		],
	),
	oneColumn(HOME_ARTICLE_NUMBERS.map((number) => articleTeaser(site, number))),
	oneColumn([libraryBlock(DOCUMENT_TYPE_IDS.textBlock, ELEMENT_IDS.deliveryAndReturns)]),
];

const LANDING_HERO_IMAGES: Record<string, string | undefined> = {
	'LO:Customer Service': articleImageId('LO', 3),
};

const aboutPage = (name: UmbMbcsText): UmbMbcsText => ({
	en: `Everything you need to know about ${name.en.toLowerCase()}.`,
	da: `Alt, du skal vide om ${name.da.toLowerCase()}.`,
});

const landingBlocks = (
	site: UmbMbcsSiteCode,
	name: UmbMbcsText,
	index: number,
	hidden: boolean,
): Array<UmbMbcsBlock> => {
	const copy = (language: UmbMbcsLanguage) => getPageCopy(site, name.en, language);
	const fallbackParagraph: UmbMbcsText = {
		en: `This page is part of ${SITES[site].name}.`,
		da: `Denne side er en del af ${SITES[site].name}.`,
	};
	const fallbackAside: UmbMbcsText = {
		en: `Explore ${name.en.toLowerCase()}.`,
		da: `Udforsk ${name.da.toLowerCase()}.`,
	};

	return [
		heroBlock(site, name, aboutPage(name), LANDING_HERO_IMAGES[`${site}:${name.en}`]),
		oneColumn([
			textBlock(
				localize((language) =>
					richTextMarkup(
						copy(language)?.headline ?? name[language],
						copy(language)?.paragraphs ?? [fallbackParagraph[language]],
					),
				),
			),
		]),
		...(hidden
			? []
			: [
					twoColumn(
						[imageBlock(productImageId(site, index % 10), name)],
						[
							textBlock(
								localize((language) => `<p>${escapeMarkup(copy(language)?.aside ?? fallbackAside[language])}</p>`),
							),
						],
					),
				]),
	];
};

const OUR_STORY_PRODUCT_NUMBERS: Record<UmbMbcsSiteCode, Array<number>> = {
	LO: [21, 52, 71, 91],
	GU: [21, 51, 61, 81],
};
const OUR_STORY_PRODUCT_LABELS = [MADE_TO_LAST, BESTSELLER, STAFF_PICK, CUSTOMER_FAVOURITE];
const OUR_STORY_ARTICLE_NUMBERS: Record<UmbMbcsSiteCode, Array<number>> = { LO: [95, 82, 94], GU: [98, 83, 81] };
const BEHIND_THE_SEAMS_CATEGORY_INDEX = 4;

const richTextMarkup = (headline: string, paragraphs: Array<string>) =>
	`<h2>${escapeMarkup(headline)}</h2>${paragraphs.map((paragraph) => `<p>${escapeMarkup(paragraph)}</p>`).join('')}`;

const ourStoryBlocks = (site: UmbMbcsSiteCode): Array<UmbMbcsBlock> => {
	const copyFor = (language: UmbMbcsLanguage) => getOurStoryCopy(site, language);
	const { section, text: caption } = fromCopy(copyFor);
	const lead = (pick: (copy: UmbMbcsOurStoryCopy) => { headline: string; text: string }) =>
		section((copy) => ({ headline: pick(copy).headline, paragraphs: [pick(copy).text] }));
	const storyImage = articleImageId(site, BEHIND_THE_SEAMS_CATEGORY_INDEX);

	return [
		heroBlock(
			site,
			pageName('Our Story'),
			caption((copy) => copy.heroSubheadline),
		),
		oneColumn([section((copy) => copy.intro)]),
		twoColumn(
			[
				imageBlock(
					storyImage,
					caption((copy) => copy.beginning.caption),
				),
			],
			[section((copy) => copy.beginning)],
		),
		twoColumn(
			[section((copy) => copy.design)],
			[
				imageBlock(
					productImageId(site, 2),
					caption((copy) => copy.design.caption),
				),
			],
		),
		oneColumn([
			textBlock(
				localize((language) => {
					const { timeline } = copyFor(language);
					return `<h2>${escapeMarkup(timeline.headline)}</h2><p>${escapeMarkup(timeline.lead)}</p>${timeline.entries
						.map((entry) => `<p><strong>${entry.year}</strong> ${escapeMarkup(entry.text)}</p>`)
						.join('')}`;
				}),
			),
		]),
		twoColumn(
			[
				imageBlock(
					heroMediaId(site),
					caption((copy) => copy.makers.caption),
				),
			],
			[section((copy) => copy.makers)],
		),
		oneColumn([section((copy) => copy.values)]),
		oneColumn([
			lead((copy) => copy.productsLead),
			...OUR_STORY_PRODUCT_NUMBERS[site].map((number, index) =>
				productTeaser(site, number, OUR_STORY_PRODUCT_LABELS[index]),
			),
		]),
		oneColumn([
			lead((copy) => copy.articlesLead),
			...OUR_STORY_ARTICLE_NUMBERS[site].map((number) => articleTeaser(site, number)),
		]),
		oneColumn([section((copy) => copy.closing)]),
	];
};

const materialShowcaseBlock = (
	headline: UmbMbcsText,
	intro: UmbMbcsText,
	materialNames: Array<string>,
): UmbMbcsBlock => ({
	elementTypeId: DOCUMENT_TYPE_IDS.materialShowcaseBlock,
	columnSpan: 12,
	values: [
		blockText('headline', headline),
		blockTextarea('intro', intro),
		blockBlockList('materials', materialNames.map(getMaterial).map(materialBlock)),
	],
});

interface UmbMbcsSection {
	headline: string;
	paragraphs: Array<string>;
}

/** Text that is rendered from copy written once per language. */
const fromCopy = <TCopy>(copyFor: (language: UmbMbcsLanguage) => TCopy) => ({
	section: (pick: (copy: TCopy) => UmbMbcsSection) =>
		textBlock(
			localize((language) => {
				const { headline, paragraphs } = pick(copyFor(language));
				return richTextMarkup(headline, paragraphs);
			}),
		),
	text: (pick: (copy: TCopy) => string) => localize((language) => pick(copyFor(language))),
});

/** The materials are lookup keys, so they are taken from the English copy. */
const materialShowcase = <TCopy extends { showcase: { headline: string; intro: string; materials: Array<string> } }>(
	copyFor: (language: UmbMbcsLanguage) => TCopy,
) => {
	const { text } = fromCopy(copyFor);
	return materialShowcaseBlock(
		text((copy) => copy.showcase.headline),
		text((copy) => copy.showcase.intro),
		copyFor('en').showcase.materials,
	);
};

const sustainabilityBlocks = (site: UmbMbcsSiteCode): Array<UmbMbcsBlock> => {
	const copyFor = (language: UmbMbcsLanguage) => getSustainabilityCopy(site, language);
	const { section, text } = fromCopy(copyFor);

	return [
		heroBlock(
			site,
			pageName('Sustainability'),
			text((copy) => copy.heroSubheadline),
		),
		oneColumn([section((copy) => copy.intro)]),
		oneColumn([materialShowcase(copyFor)]),
		twoColumn(
			[section((copy) => copy.goals)],
			[
				imageBlock(
					articleImageId(site, 1),
					text((copy) => copy.goals.caption),
				),
			],
		),
		oneColumn([section((copy) => copy.closing)]),
	];
};

const aboutUsBlocks = (site: UmbMbcsSiteCode): Array<UmbMbcsBlock> => {
	const copyFor = (language: UmbMbcsLanguage) => getAboutUsCopy(site, language);
	const { section, text } = fromCopy(copyFor);
	const intro = fromCopy((language) => getPageCopy(site, 'About Us', language));

	return [
		heroBlock(site, pageName('About Us'), {
			en: 'Who we are, how we work and what we care about.',
			da: 'Hvem vi er, hvordan vi arbejder, og hvad vi går op i.',
		}),
		...(getPageCopy(site, 'About Us', 'en') ? [oneColumn([intro.section((copy) => copy!)])] : []),
		oneColumn([section((copy) => copy.lead)]),
		oneColumn([materialShowcase(copyFor)]),
		twoColumn(
			[
				imageBlock(
					productImageId(site, 2),
					text((copy) => copy.criteria.caption),
				),
			],
			[section((copy) => copy.criteria)],
		),
		oneColumn([section((copy) => copy.closing)]),
	];
};

const FIRST_LEVEL_PAGE_BLOCKS: Record<string, (site: UmbMbcsSiteCode) => Array<UmbMbcsBlock>> = {
	'About Us': aboutUsBlocks,
};

const CHILD_PAGE_BLOCKS: Record<string, (site: UmbMbcsSiteCode) => Array<UmbMbcsBlock>> = {
	'Our Story': ourStoryBlocks,
	Sustainability: sustainabilityBlocks,
};

const buildPages = (
	site: UmbMbcsSiteCode,
	pages: Array<UmbMbcsPage>,
	parentId: string,
	isFirstLevel: boolean,
	output: Array<UmbMockDocumentModel>,
) => {
	const siteName = SITES[site].name;
	const productRows = site === 'LO' ? littleOnesProducts : outdoorShopProducts;
	const articleRows = site === 'LO' ? littleOnesArticles : outdoorShopArticles;
	const storeRows = site === 'LO' ? littleOnesStores : outdoorShopStores;

	pages.forEach((entry, index) => {
		const id =
			entry.kind === 'products'
				? productsNodeId(site)
				: entry.kind === 'articles'
					? articlesNodeId(site)
					: entry.kind === 'stores'
						? storesNodeId(site)
						: mbcsId('document', (site === 'LO' ? 100 : 500) + ++pageCounter);
		const intro: UmbMbcsText = {
			en: `Everything from ${siteName}, in one place.`,
			da: `Alt fra ${siteName} samlet ét sted.`,
		};

		if (entry.kind) {
			const isProducts = entry.kind === 'products';
			const isStores = entry.kind === 'stores';
			const listing = isProducts
				? {
						documentTypeId: DOCUMENT_TYPE_IDS.products,
					}
				: isStores
					? {
							documentTypeId: DOCUMENT_TYPE_IDS.stores,
						}
					: {
							documentTypeId: DOCUMENT_TYPE_IDS.articles,
						};
			output.push(
				createDocument({
					id,
					parentId,
					...listing,
					name: entry.name,
					updateDate: '2026-09-01T10:00:00.000Z',
					values: [
						...textValue('title', entry.name),
						...textareaValue('intro', intro),
						...mediaPickerValue('heroImage', heroMediaId(site)),
						...(isProducts ? elementPickerValue('promotions', PROMOTION_IDS[site].slice(-1)) : []),
						...blockGridValue('content', [heroBlock(site, entry.name, intro)]),
						...seoValues(siteName, entry.name, intro),
					],
				}),
			);
			output.push(
				...(isProducts
					? buildProducts(site, productRows, id)
					: isStores
						? buildStores(site, storeRows, id)
						: buildArticles(site, articleRows, productRows, id)),
			);
			return;
		}

		const hidden = entry.hidden ?? false;
		output.push(
			createDocument({
				id,
				parentId,
				documentTypeId: DOCUMENT_TYPE_IDS.contentPage,
				name: entry.name,
				updateDate: '2026-09-01T10:00:00.000Z',
				values: [
					...(isFirstLevel
						? blockGridValue(
								'content',
								FIRST_LEVEL_PAGE_BLOCKS[entry.name.en]?.(site) ?? landingBlocks(site, entry.name, index, hidden),
							)
						: CHILD_PAGE_BLOCKS[entry.name.en]
							? blockGridValue('content', CHILD_PAGE_BLOCKS[entry.name.en](site))
							: []),
					...seoValues(siteName, entry.name, aboutPage(entry.name), {
						excludeFromSitemap: hidden,
					}),
				],
			}),
		);

		if (entry.children) buildPages(site, entry.children, id, false, output);
	});
};

const buildSite = (site: UmbMbcsSiteCode, pages: Array<UmbMbcsPage>): Array<UmbMockDocumentModel> => {
	const { name, domains } = SITES[site];
	const id = rootId(site);
	const output: Array<UmbMockDocumentModel> = [
		createDocument({
			id,
			parentId: null,
			documentTypeId: DOCUMENT_TYPE_IDS.siteRoot,
			name: sameInAllLanguages(name),
			updateDate: '2026-09-01T10:00:00.000Z',
			domains: { defaultIsoCode: CULTURE_EN, domains },
			values: [
				...textValue('siteName', sameInAllLanguages(name)),
				...mediaPickerValue('logo', logoMediaId(site)),
				...elementPickerValue('promotions', PROMOTION_IDS[site]),
				...blockGridValue('content', homeBlocks(site), [CULTURE_EN]),
				...seoValues(
					name,
					sameInAllLanguages(name),
					{
						en: `Welcome to ${name}. Quality clothing, made to last.`,
						da: `Velkommen til ${name}. Kvalitetstøj, der er lavet til at holde.`,
					},
					{
						ogImageId: heroMediaId(site),
					},
				),
			],
		}),
	];

	buildPages(site, pages, id, true, output);
	return output;
};

export const data: Array<UmbMockDocumentModel> = [
	...buildSite('LO', LITTLE_ONES_PAGES),
	...buildSite('GU', OUTDOOR_SHOP_PAGES),
];
