import type { UmbMockDictionaryModel } from '../../mock-data-set.types.js';
import { CULTURE_DA, CULTURE_EN } from './ids.js';

const items: Array<[name: string, en: string, da: string]> = [
	['AddToBasket', 'Add to basket', 'Læg i kurv'],
	['SizeGuide', 'Size guide', 'Størrelsesguide'],
	['FreeDelivery', 'Free delivery', 'Gratis levering'],
	['OutOfStock', 'Out of stock', 'Udsolgt'],
	['Returns', 'Free returns within 30 days', 'Gratis returnering inden for 30 dage'],
	['Search', 'Search the shop', 'Søg i butikken'],
	['Checkout', 'Go to checkout', 'Gå til kassen'],
	['Newsletter', 'Sign up for our newsletter', 'Tilmeld dig vores nyhedsbrev'],
];

export const data: Array<UmbMockDictionaryModel> = items.map(([name, en, da], index) => ({
	name,
	id: `mbcs-dictionary-${index + 1}-id`,
	parent: null,
	hasChildren: false,
	translatedIsoCodes: [CULTURE_EN, CULTURE_DA],
	translations: [
		{ isoCode: CULTURE_EN, translation: en },
		{ isoCode: CULTURE_DA, translation: da },
	],
	flags: [],
}));
