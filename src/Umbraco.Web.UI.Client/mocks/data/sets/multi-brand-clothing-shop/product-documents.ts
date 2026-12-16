import type { UmbMbcsSiteCode } from './catalog.js';
import { localize, type UmbMbcsText } from './localized-text.js';

export const PRODUCT_DOCUMENT_CATEGORIES = [
	'Manual',
	'Washing Guide',
	'Care Guide',
	'Size & Fit Guide',
	'Warranty',
	'Safety Information',
	'Certificate',
	'Technical Data Sheet',
	'Repair Guide',
	'Inspirational Brochure',
	'Lookbook',
	'Test Report',
] as const;

export type UmbMbcsProductDocumentCategory = (typeof PRODUCT_DOCUMENT_CATEGORIES)[number];

export interface UmbMbcsProductDocument {
	category: UmbMbcsProductDocumentCategory;
	title: UmbMbcsText;
	summary: UmbMbcsText;
	languages: Array<string>;
	version: string;
	pageCount: number;
	/** YYYY-MM-DD */
	revisionDate: string;
	showOnProductPage: boolean;
	isDraft: boolean;
}

const SHOES_CATEGORY_INDEX = 8;
const ACCESSORY_CATEGORY_INDEX = 9;
const OUTERWEAR_CATEGORY_INDEX = 5;
const OUTDOOR_CATEGORY_INDEX = 6;

const BROCHURES: Record<UmbMbcsSiteCode, Array<UmbMbcsText>> = {
	LO: [
		{ en: 'Little Explorers – Rainy Day Adventures', da: 'Små opdagelsesrejsende – eventyr i regnvejr' },
		{ en: 'The Cosy Autumn Edit', da: 'Hyggeligt til efteråret' },
		{ en: 'First Year Favourites', da: 'Favoritter til det første år' },
		{ en: 'Playground Season Lookbook', da: 'Lookbook: legepladssæson' },
		{ en: 'Summer by the Sea', da: 'Sommer ved havet' },
		{ en: 'Little Ones Gift Inspiration', da: 'Gaveinspiration til de små' },
	],
	GU: [
		{ en: 'Autumn/Winter 2026 Lookbook', da: 'Lookbook efterår/vinter 2026' },
		{ en: 'Weekend Outdoors', da: 'Weekend i det fri' },
		{ en: 'The Workwear Edit', da: 'Garderoben til arbejdsdagen' },
		{ en: 'Slow Sunday Loungewear', da: 'Loungewear til en langsom søndag' },
		{ en: 'The Nordic Wardrobe', da: 'Den nordiske garderobe' },
		{ en: 'Built for Weather', da: 'Klar til alt slags vejr' },
	],
};

const OPTIONAL_LANGUAGES = ['German', 'Swedish', 'Norwegian'];

interface UmbMbcsDocumentSpec {
	category: UmbMbcsProductDocumentCategory;
	title: UmbMbcsText;
	summary: UmbMbcsText;
	pages: [min: number, max: number];
	/** Defaults to true. */
	isPublic?: boolean;
	/** Certificates and declarations are issued in English only. */
	englishOnly?: boolean;
}

const hasAny = (tags: Set<string>, ...candidates: Array<string>) => candidates.some((tag) => tags.has(tag));

const careDocument = (tags: Set<string>, categoryIndex: number): UmbMbcsDocumentSpec => {
	if (categoryIndex === SHOES_CATEGORY_INDEX) {
		return hasAny(tags, 'leather', 'suede')
			? {
					category: 'Care Guide',
					title: { en: 'Leather Care Guide', da: 'Plejeguide til læder' },
					summary: {
						en: 'How to clean, condition and waterproof leather, so the shoes keep their shape through many seasons.',
						da: 'Sådan rengør, plejer og imprægnerer du læder, så skoene holder formen i mange sæsoner.',
					},
					pages: [2, 4],
				}
			: {
					category: 'Care Guide',
					title: { en: 'Shoe Care Guide', da: 'Plejeguide til sko' },
					summary: {
						en: 'Cleaning, drying and storing advice, including what to do after a wet walk.',
						da: 'Råd om rengøring, tørring og opbevaring – også om, hvad du gør efter en våd gåtur.',
					},
					pages: [2, 3],
				};
	}

	if (hasAny(tags, 'leather', 'suede')) {
		return {
			category: 'Care Guide',
			title: { en: 'Leather Care Guide', da: 'Plejeguide til læder' },
			summary: {
				en: 'Cleaning and conditioning advice that keeps the leather supple and prevents cracking.',
				da: 'Råd om rengøring og pleje, der holder læderet smidigt og forhindrer revner.',
			},
			pages: [2, 4],
		};
	}

	if (hasAny(tags, 'down')) {
		return {
			category: 'Care Guide',
			title: { en: 'Down Care Guide', da: 'Plejeguide til dun' },
			summary: {
				en: 'Washing, tumble drying with dryer balls and storing down so it keeps its loft.',
				da: 'Vask, tørretumbling med tørrebolde og opbevaring af dun, så det bevarer fylden.',
			},
			pages: [2, 4],
		};
	}

	if (hasAny(tags, 'merino', 'wool', 'cashmere', 'alpaca')) {
		return {
			category: 'Washing Guide',
			title: { en: 'Wool Washing Guide', da: 'Vaskeguide til uld' },
			summary: {
				en: 'Hand wash or wool cycle at 30 °C, dry flat, and keep it away from direct heat.',
				da: 'Håndvask eller uldprogram ved 30 °C, tør liggende og hold den væk fra direkte varme.',
			},
			pages: [2, 4],
		};
	}

	if (hasAny(tags, 'silk')) {
		return {
			category: 'Washing Guide',
			title: { en: 'Silk Care Guide', da: 'Plejeguide til silke' },
			summary: {
				en: 'Gentle hand wash, no wringing, and how to press silk without leaving marks.',
				da: 'Skånsom håndvask uden at vride – og sådan stryger du silke uden at efterlade mærker.',
			},
			pages: [2, 3],
		};
	}

	if (hasAny(tags, 'denim', 'jeans')) {
		return {
			category: 'Washing Guide',
			title: { en: 'Denim Care Guide', da: 'Plejeguide til denim' },
			summary: {
				en: 'Wash inside out and rarely, to keep the colour and the fit.',
				da: 'Vask med vrangen ud og sjældent, så farven og pasformen holder.',
			},
			pages: [2, 3],
		};
	}

	if (hasAny(tags, 'linen')) {
		return {
			category: 'Washing Guide',
			title: { en: 'Linen Care Guide', da: 'Plejeguide til hør' },
			summary: {
				en: 'Linen gets softer with every wash. Wash cool, line dry and iron while damp.',
				da: 'Hør bliver blødere for hver vask. Vask ved lav temperatur, tør på snor og stryg, mens den er fugtig.',
			},
			pages: [2, 3],
		};
	}

	if (hasAny(tags, 'rainwear', 'rain', 'outdoor', 'softshell', 'waxed cotton')) {
		return {
			category: 'Washing Guide',
			title: { en: 'Technical Fabric Washing Guide', da: 'Vaskeguide til tekniske materialer' },
			summary: {
				en: 'Wash without fabric softener and tumble dry on low to reactivate the water-repellent finish.',
				da: 'Vask uden skyllemiddel og tørretumbl ved lav varme for at genaktivere den vandafvisende overfladebehandling.',
			},
			pages: [2, 4],
		};
	}

	return {
		category: 'Washing Guide',
		title: { en: 'Washing Guide', da: 'Vaskeguide' },
		summary: {
			en: 'Wash at 40 °C with similar colours, and tumble dry on low. Includes a symbol-by-symbol care label explainer.',
			da: 'Vask ved 40 °C med lignende farver og tørretumbl ved lav varme. Med en forklaring af alle symbolerne på vaskemærket.',
		},
		pages: [2, 4],
	};
};

const warrantyDocument = (site: UmbMbcsSiteCode, categoryIndex: number): UmbMbcsDocumentSpec => {
	if (site === 'LO') {
		return {
			category: 'Warranty',
			title: { en: '2-Year Quality Promise', da: '2 års kvalitetsløfte' },
			summary: {
				en: 'If a seam gives way or the fabric fails within two years of normal use, we repair or replace it.',
				da: 'Hvis en søm går op, eller stoffet giver efter inden for to års normal brug, reparerer eller erstatter vi det.',
			},
			pages: [2, 4],
		};
	}

	return categoryIndex === OUTERWEAR_CATEGORY_INDEX || categoryIndex === OUTDOOR_CATEGORY_INDEX
		? {
				category: 'Warranty',
				title: { en: 'Lifetime Guarantee Certificate', da: 'Livstidsgaranti' },
				summary: {
					en: 'Covers manufacturing faults for the life of the product, with free repairs at any of our stores.',
					da: 'Dækker fabrikationsfejl i hele produktets levetid med gratis reparation i alle vores butikker.',
				},
				pages: [2, 4],
			}
		: {
				category: 'Warranty',
				title: { en: 'Warranty Card', da: 'Garantibevis' },
				summary: {
					en: 'Two years of cover against manufacturing faults. Keep it together with your receipt.',
					da: 'To års garanti mod fabrikationsfejl. Gem det sammen med din kvittering.',
				},
				pages: [1, 2],
			};
};

const tagDocuments = (tags: Set<string>): Array<UmbMbcsDocumentSpec> => {
	const documents: Array<UmbMbcsDocumentSpec> = [];

	if (hasAny(tags, 'organic cotton')) {
		documents.push({
			category: 'Certificate',
			title: { en: 'GOTS Organic Certificate', da: 'GOTS-certifikat for økologi' },
			summary: {
				en: 'Proof that the cotton is grown and processed to the Global Organic Textile Standard.',
				da: 'Dokumentation for, at bomulden er dyrket og forarbejdet efter Global Organic Textile Standard.',
			},
			pages: [1, 2],
			englishOnly: true,
		});
	}

	if (hasAny(tags, 'down')) {
		documents.push({
			category: 'Certificate',
			title: { en: 'Responsible Down Standard Certificate', da: 'Responsible Down Standard-certifikat' },
			summary: {
				en: 'Certifies that the down comes from birds that have not been live-plucked or force-fed.',
				da: 'Bekræfter, at dunene kommer fra fugle, der hverken er blevet plukket levende eller tvangsfodret.',
			},
			pages: [1, 2],
			englishOnly: true,
		});
	}

	if (hasAny(tags, 'merino', 'wool')) {
		documents.push({
			category: 'Certificate',
			title: { en: 'Mulesing-Free Wool Declaration', da: 'Erklæring om mulesingfri uld' },
			summary: {
				en: 'Declaration from the supplier that the wool comes from farms that do not practise mulesing.',
				da: 'Erklæring fra leverandøren om, at ulden kommer fra gårde, der ikke praktiserer mulesing.',
			},
			pages: [1, 2],
			englishOnly: true,
		});
	}

	if (hasAny(tags, 'uv protection')) {
		documents.push({
			category: 'Test Report',
			title: { en: 'UPF 50+ Test Certificate', da: 'Testcertifikat for UPF 50+' },
			summary: {
				en: 'Independent laboratory test confirming the sun protection factor of the fabric, also after 40 washes.',
				da: 'Uafhængig laboratorietest, der bekræfter stoffets solbeskyttelsesfaktor – også efter 40 vaske.',
			},
			pages: [2, 4],
			englishOnly: true,
		});
	}

	if (hasAny(tags, 'rainwear', 'rain')) {
		documents.push(
			{
				category: 'Technical Data Sheet',
				title: { en: 'Waterproof Rating Data Sheet (10,000 mm)', da: 'Datablad for vandtæthed (10.000 mm)' },
				summary: {
					en: 'Water column, breathability and seam-taping specifications for the waterproof fabric.',
					da: 'Vandsøjle, åndbarhed og specifikationer for tapede sømme i det vandtætte materiale.',
				},
				pages: [2, 4],
			},
			{
				category: 'Care Guide',
				title: { en: 'Re-proofing Guide', da: 'Guide til imprægnering' },
				summary: {
					en: 'When and how to restore the water-repellent finish with a wash-in or spray-on treatment.',
					da: 'Hvornår og hvordan du genopretter den vandafvisende overfladebehandling med imprægnering til vask eller spray.',
				},
				pages: [2, 3],
			},
		);
	}

	if (hasAny(tags, 'waxed cotton')) {
		documents.push({
			category: 'Manual',
			title: { en: 'Re-waxing Manual', da: 'Vejledning i genvoksning' },
			summary: {
				en: 'Step-by-step instructions for re-waxing the jacket at home, including how much wax to use.',
				da: 'Trin-for-trin-vejledning i at genvokse jakken derhjemme – og hvor meget voks du skal bruge.',
			},
			pages: [4, 8],
		});
	}

	if (hasAny(tags, 'cashmere')) {
		documents.push({
			category: 'Care Guide',
			title: { en: 'Pilling & De-pilling Guide', da: 'Guide til fnuller og fjernelse af fnuller' },
			summary: {
				en: 'Why cashmere pills, and how to remove it without damaging the fibres.',
				da: 'Hvorfor kashmir fnulrer, og hvordan du fjerner fnullerne uden at beskadige fibrene.',
			},
			pages: [2, 3],
		});
	}

	if (hasAny(tags, 'sleeping bags')) {
		documents.push({
			category: 'Safety Information',
			title: { en: 'Safe Sleep Guide & TOG Chart', da: 'Guide til sikker søvn og TOG-oversigt' },
			summary: {
				en: 'Which TOG rating fits which room temperature, and how to dress a child underneath.',
				da: 'Hvilken TOG-værdi passer til hvilken rumtemperatur, og hvad barnet skal have på indenunder.',
			},
			pages: [4, 6],
		});
	}

	if (hasAny(tags, 'pyjamas', 'sleepwear', 'nightgowns', 'bathrobes')) {
		documents.push({
			category: 'Safety Information',
			title: { en: 'Flammability Declaration', da: 'Erklæring om brændbarhed' },
			summary: {
				en: 'Declaration of conformity with the flammability requirements for nightwear.',
				da: 'Overensstemmelseserklæring for kravene til brændbarhed i nattøj.',
			},
			pages: [1, 2],
			englishOnly: true,
		});
	}

	if (hasAny(tags, 'baby', 'newborn')) {
		documents.push({
			category: 'Safety Information',
			title: {
				en: 'Safety Information – Cords & Small Parts (EN 14682)',
				da: 'Sikkerhedsinformation – snore og smådele (EN 14682)',
			},
			summary: {
				en: 'Describes how cords, buttons and fasteners are secured, in line with EN 14682.',
				da: 'Beskriver, hvordan snore, knapper og lukninger er sikret i overensstemmelse med EN 14682.',
			},
			pages: [2, 4],
		});
	}

	if (hasAny(tags, 'snowsuits', 'overalls')) {
		documents.push({
			category: 'Manual',
			title: { en: 'Snowsuit Fitting Guide', da: 'Pasformsguide til flyverdragter' },
			summary: {
				en: 'How to size, layer and adjust the suit so it stays warm and allows free movement.',
				da: 'Sådan vælger du størrelse, klæder på i lag og justerer dragten, så den holder varmen og giver frihed til at bevæge sig.',
			},
			pages: [4, 8],
		});
	}

	if (hasAny(tags, 'hiking')) {
		documents.push({
			category: 'Repair Guide',
			title: { en: 'Resoling Service Guide', da: 'Guide til nye såler' },
			summary: {
				en: 'When the sole is worn, we can resole the boots. This explains how to send them in.',
				da: 'Når sålen er slidt, kan vi sætte nye såler på støvlerne. Her kan du læse, hvordan du sender dem ind.',
			},
			pages: [2, 4],
		});
	}

	if (hasAny(tags, 'running')) {
		documents.push({
			category: 'Manual',
			title: { en: 'Running Shoe Mileage Guide', da: 'Guide til løbeskoens levetid' },
			summary: {
				en: 'How many kilometres to expect from the cushioning, and the signs that it is time for a new pair.',
				da: 'Hvor mange kilometer du kan forvente af dæmpningen, og tegnene på, at det er tid til et nyt par.',
			},
			pages: [4, 8],
		});
	}

	if (hasAny(tags, 'backpacks')) {
		documents.push({
			category: 'Manual',
			title: { en: 'Backpack Fit & Packing Manual', da: 'Vejledning i tilpasning og pakning af rygsæk' },
			summary: {
				en: 'Adjusting the straps for your back length, packing the weight right, and closing the roll-top.',
				da: 'Sådan justerer du remmene efter din ryglængde, fordeler vægten rigtigt og lukker rulletoppen.',
			},
			pages: [8, 16],
		});
	}

	if (hasAny(tags, 'travel')) {
		documents.push({
			category: 'Manual',
			title: { en: 'Travel Packing Manual', da: 'Pakkevejledning til rejsen' },
			summary: {
				en: 'Packing tips for a weekend away, with a checklist to print.',
				da: 'Pakketips til en weekend væk – med en tjekliste, du kan printe.',
			},
			pages: [6, 12],
		});
	}

	if (hasAny(tags, 'gift set')) {
		documents.push({
			category: 'Inspirational Brochure',
			title: { en: 'Gift Note Card', da: 'Hilsenkort' },
			summary: {
				en: 'A printable greeting card to go with the gift set.',
				da: 'Et kort med hilsen til print, som kan følge med gavesættet.',
			},
			pages: [1, 2],
		});
	}

	if (hasAny(tags, 'christmas')) {
		documents.push({
			category: 'Lookbook',
			title: { en: 'Family Pyjama Lookbook', da: 'Lookbook: pyjamas til hele familien' },
			summary: {
				en: 'Matching Christmas pyjamas for the whole family, with ideas for the morning photo.',
				da: 'Matchende julepyjamas til hele familien – med idéer til morgenbilledet.',
			},
			pages: [16, 24],
		});
	}

	return documents;
};

const sizeGuide = (site: UmbMbcsSiteCode, tags: Set<string>): UmbMbcsDocumentSpec => {
	if (site === 'LO') {
		const group: UmbMbcsText = hasAny(tags, 'baby', 'newborn')
			? { en: 'Baby', da: 'baby' }
			: hasAny(tags, 'toddler')
				? { en: 'Toddler', da: 'småbørn' }
				: { en: 'Kids', da: 'børn' };
		return {
			category: 'Size & Fit Guide',
			title: { en: `${group.en} Size Chart`, da: `Størrelsesskema – ${group.da}` },
			summary: {
				en: 'Height, chest and waist measurements per size, plus tips on sizing up for growth.',
				da: 'Højde-, bryst- og taljemål for hver størrelse – plus tips til at vælge en størrelse større, så der er plads til at vokse.',
			},
			pages: [2, 4],
		};
	}

	const group: UmbMbcsText = hasAny(tags, 'women')
		? { en: "Women's", da: 'dame' }
		: hasAny(tags, 'men')
			? { en: "Men's", da: 'herre' }
			: { en: 'Unisex', da: 'unisex' };
	return {
		category: 'Size & Fit Guide',
		title: { en: `${group.en} Size Chart`, da: `Størrelsesskema – ${group.da}` },
		summary: {
			en: 'Measurements per size and how this cut fits compared with our other styles.',
			da: 'Mål for hver størrelse, og hvordan denne model passer i forhold til vores andre styles.',
		},
		pages: [2, 4],
	};
};

const categoryDocuments = (
	site: UmbMbcsSiteCode,
	categoryIndex: number,
	tags: Set<string>,
	number: number,
): Array<UmbMbcsDocumentSpec> => {
	const documents: Array<UmbMbcsDocumentSpec> = [];

	if (categoryIndex === SHOES_CATEGORY_INDEX) {
		documents.push({
			category: 'Size & Fit Guide',
			title: { en: 'Printable Foot Measuring Template', da: 'Skabelon til fodmåling (til print)' },
			summary: {
				en: 'Print at 100 %, stand on the sheet and find the right size in minutes.',
				da: 'Print i 100 %, stil dig på arket og find den rigtige størrelse på få minutter.',
			},
			pages: [1, 2],
		});
	} else if (categoryIndex !== ACCESSORY_CATEGORY_INDEX && number % 3 === 1) {
		documents.push(sizeGuide(site, tags));
	}

	if (categoryIndex === OUTERWEAR_CATEGORY_INDEX || categoryIndex === OUTDOOR_CATEGORY_INDEX) {
		documents.push({
			category: 'Technical Data Sheet',
			title: { en: 'Technical Data Sheet', da: 'Teknisk datablad' },
			summary: {
				en: 'Fabric weights, insulation values, temperature range and seam construction at a glance.',
				da: 'Stofvægt, isoleringsværdier, temperaturinterval og sømkonstruktion på ét blik.',
			},
			pages: [2, 6],
		});

		documents.push(
			site === 'LO'
				? {
						category: 'Manual',
						title: { en: 'Layering Guide for Little Explorers', da: 'Lag-på-lag-guide til små opdagelsesrejsende' },
						summary: {
							en: 'What to put on under the outer layer at different temperatures, from 10 °C down to −10 °C.',
							da: 'Hvad barnet skal have på under yderlaget ved forskellige temperaturer, fra 10 °C ned til −10 °C.',
						},
						pages: [4, 8],
					}
				: number % 2 === 0
					? {
							category: 'Repair Guide',
							title: { en: 'Field Repair Manual', da: 'Reparationsvejledning til turen' },
							summary: {
								en: 'Fix a torn seam, a broken zip or a punctured membrane on the trail.',
								da: 'Reparer en revnet søm, en ødelagt lynlås eller en punkteret membran, mens du er på tur.',
							},
							pages: [8, 16],
						}
					: {
							category: 'Manual',
							title: { en: 'Layering System Guide', da: 'Guide til lag-på-lag-princippet' },
							summary: {
								en: 'Base layer, mid layer, shell: combine them for the weather you are heading into.',
								da: 'Inderlag, mellemlag og skallag: kombiner dem efter det vejr, du skal ud i.',
							},
							pages: [6, 12],
						},
		);
	}

	return documents;
};

/** Deterministic spread over the document metadata, so collection columns show a realistic mix. */
const finalize = (
	spec: UmbMbcsDocumentSpec,
	productName: UmbMbcsText,
	number: number,
	index: number,
	prefixWithProduct: boolean,
): UmbMbcsProductDocument => {
	const seed = number + index * 3;
	const [minPages, maxPages] = spec.pages;
	const monthsFromStart = (number * 7 + index * 5) % 20;
	const day = 1 + ((number * 3 + index) % 27);
	const revision = new Date(Date.UTC(2025, monthsFromStart, day));
	const languages = spec.englishOnly ? ['English'] : ['English', 'Danish'];

	if (!spec.englishOnly) {
		OPTIONAL_LANGUAGES.forEach((language, languageIndex) => {
			if (seed % [3, 5, 7][languageIndex] === 0) languages.push(language);
		});
	}

	return {
		category: spec.category,
		title: prefixWithProduct
			? localize((language) => `${productName[language]} – ${spec.title[language]}`)
			: spec.title,
		summary: spec.summary,
		languages,
		version: `v${1 + (seed % 3)}.${(number * (index + 1)) % 4}`,
		pageCount: minPages + (seed % (maxPages - minPages + 1)),
		revisionDate: revision.toISOString().slice(0, 10),
		showOnProductPage: spec.isPublic ?? true,
		isDraft: seed % 13 === 0,
	};
};

/**
 * Between three and six documents per product: the ones every product has (care and warranty), the ones its tags
 * point at, and the ones typical for its category.
 */
export const getProductDocuments = (
	site: UmbMbcsSiteCode,
	categoryIndex: number,
	tagList: Array<string>,
	productName: UmbMbcsText,
	number: number,
): Array<UmbMbcsProductDocument> => {
	const tags = new Set(tagList.map((tag) => tag.toLowerCase()));

	const specs: Array<UmbMbcsDocumentSpec> = [
		careDocument(tags, categoryIndex),
		warrantyDocument(site, categoryIndex),
		...tagDocuments(tags),
		...categoryDocuments(site, categoryIndex, tags, number),
	];

	if (number % 3 === 0) {
		const brochure = BROCHURES[site][(number / 3) % BROCHURES[site].length];
		specs.push({
			category: number % 2 === 0 ? 'Lookbook' : 'Inspirational Brochure',
			title: brochure,
			summary: {
				en: `${brochure.en}: styling ideas and outfit inspiration built around this product.`,
				da: `${brochure.da}: stylingidéer og outfitinspiration med udgangspunkt i dette produkt.`,
			},
			pages: [16, 48],
		});
	}

	if (number % 4 === 2) {
		specs.push({
			category: 'Test Report',
			title: { en: 'Supplier Lab Test Report', da: 'Laboratorierapport fra leverandøren' },
			summary: {
				en: 'Internal: colour fastness, shrinkage and seam strength results from the supplier laboratory.',
				da: 'Internt: resultater for farveægthed, krympning og sømstyrke fra leverandørens laboratorium.',
			},
			pages: [8, 20],
			isPublic: false,
			englishOnly: true,
		});
	}

	if (number % 5 === 0) {
		specs.push({
			category: 'Technical Data Sheet',
			title: { en: 'Care Label Specification', da: 'Specifikation af vaskemærke' },
			summary: {
				en: 'Internal: the exact wording and symbols for the care label, as approved by the supplier.',
				da: 'Internt: den præcise ordlyd og de symboler på vaskemærket, som leverandøren har godkendt.',
			},
			pages: [1, 2],
			isPublic: false,
			englishOnly: true,
		});
	}

	const seen = new Set<string>();

	return specs
		.filter((spec) => !seen.has(spec.title.en) && !!seen.add(spec.title.en))
		.map((spec, index) =>
			finalize(spec, productName, number, index, !BROCHURES[site].some((brochure) => brochure.en === spec.title.en)),
		);
};
