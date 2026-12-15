import type { UmbMbcsSiteCode } from './catalog.js';
import type { UmbMbcsLanguage } from './localized-text.js';

export interface UmbMbcsAboutUsCopy {
	lead: { headline: string; paragraphs: Array<string> };
	showcase: { headline: string; intro: string; materials: Array<string> };
	criteria: { headline: string; paragraphs: Array<string>; caption: string };
	closing: { headline: string; paragraphs: Array<string> };
}

const littleOnes: UmbMbcsAboutUsCopy = {
	lead: {
		headline: 'It all starts with the fabric',
		paragraphs: [
			'Good children’s clothes are decided long before the first stitch. Whether a bodysuit stays soft after fifty washes, whether a knee survives a summer of crawling and whether a jacket keeps a child dry on a grey Danish morning all comes down to one thing: what the garment is made of.',
			'That is why we spend more time choosing materials than almost anything else. We test fibres against real life, ask our suppliers hard questions and say no to materials that look good on paper but do not hold up on the playground.',
			'Here are the materials we rely on, and what each one is good at.',
		],
	},
	showcase: {
		headline: 'Quality materials, chosen on purpose',
		intro: 'The fibres and finishes behind our everyday clothes.',
		materials: [
			'Organic cotton',
			'Merino wool',
			'Bamboo viscose',
			'Recycled polyester',
			'Linen',
			'Waterproof membrane',
		],
	},
	criteria: {
		headline: 'How we choose a material',
		caption: 'Checking a new fabric for softness',
		paragraphs: [
			'We ask four questions of every material. Is it gentle on skin? Will it last? Can it be washed and worn again and again? And can we tell you honestly where it comes from?',
			'If the answer to any of them is no, it does not make it into a collection, however good it looks.',
		],
	},
	closing: {
		headline: 'Quality you can feel',
		paragraphs: [
			'You will find the same materials, and the same honesty about them, on every product page. If you want to know more, our Sustainability page explains how we think about responsibility, and Our Story shows where it all began.',
		],
	},
};

const outdoorShop: UmbMbcsAboutUsCopy = {
	lead: {
		headline: 'It all starts with the fabric',
		paragraphs: [
			'A good garment is decided long before the first stitch. Whether a sweater keeps its shape after years of washing, whether a shell keeps you dry on the coast and whether a shirt still looks good after a decade comes down to one thing: what it is made of.',
			'That is why materials are where we spend most of our time. We test fibres against real weather and real wear, ask our suppliers hard questions and say no to materials that look good in a catalogue but do not hold up.',
			'Here are the materials we rely on, and what each one is good at.',
		],
	},
	showcase: {
		headline: 'Quality materials, chosen on purpose',
		intro: 'The fibres and finishes behind our clothes.',
		materials: ['Organic cotton', 'Merino wool', 'Linen', 'Recycled polyester', 'Silk', 'Waterproof membrane'],
	},
	criteria: {
		headline: 'How we choose a material',
		caption: 'Testing a new knit in the studio',
		paragraphs: [
			'We ask four questions of every material. Does it feel good against the skin? Will it last? Can it be repaired and cared for properly? And can we tell you honestly where it comes from?',
			'If the answer to any of them is no, it does not make it into a collection, however good it looks.',
		],
	},
	closing: {
		headline: 'Quality you can feel',
		paragraphs: [
			'You will find the same materials, and the same honesty about them, on every product page. If you want to know more, our Sustainability page explains how we think about responsibility, and Our Story shows where it all began.',
		],
	},
};

const littleOnesDa: UmbMbcsAboutUsCopy = {
	lead: {
		headline: 'Det hele starter med stoffet',
		paragraphs: [
			'Godt børnetøj bliver til længe før det første sting. Om en body stadig er blød efter halvtreds vaske, om et knæ overlever en hel sommer med kravleture, og om en jakke holder barnet tørt en grå dansk morgen, handler i bund og grund om én ting: hvad tøjet er lavet af.',
			'Derfor bruger vi mere tid på at vælge materialer end på næsten noget andet. Vi tester fibrene mod det virkelige liv, stiller vores leverandører de svære spørgsmål og siger nej til materialer, der ser godt ud på papiret, men ikke holder på legepladsen.',
			'Her er de materialer, vi stoler på – og hvad de hver især er gode til.',
		],
	},
	showcase: {
		headline: 'Kvalitetsmaterialer, valgt med omhu',
		intro: 'Fibrene og finishen bag vores hverdagstøj.',
		materials: [
			'Organic cotton',
			'Merino wool',
			'Bamboo viscose',
			'Recycled polyester',
			'Linen',
			'Waterproof membrane',
		],
	},
	criteria: {
		headline: 'Sådan vælger vi et materiale',
		caption: 'Et nyt stof bliver tjekket for blødhed',
		paragraphs: [
			'Vi stiller fire spørgsmål til hvert eneste materiale. Er det skånsomt mod huden? Holder det? Kan det vaskes og bruges igen og igen? Og kan vi ærligt fortælle dig, hvor det kommer fra?',
			'Hvis svaret på bare ét af dem er nej, kommer det ikke med i en kollektion – uanset hvor godt det ser ud.',
		],
	},
	closing: {
		headline: 'Kvalitet, du kan mærke',
		paragraphs: [
			'Du finder de samme materialer – og den samme ærlighed om dem – på hver eneste produktside. Vil du vide mere, kan du læse om, hvordan vi tænker ansvar, på vores side om bæredygtighed, og under Vores historie kan du se, hvor det hele begyndte.',
		],
	},
};

const outdoorShopDa: UmbMbcsAboutUsCopy = {
	lead: {
		headline: 'Det hele starter med stoffet',
		paragraphs: [
			'Et godt stykke tøj bliver til længe før det første sting. Om en sweater holder formen efter mange års vask, om en skaljakke holder dig tør ude ved kysten, og om en skjorte stadig ser godt ud efter ti år, handler om én ting: hvad den er lavet af.',
			'Derfor er det materialerne, vi bruger mest tid på. Vi tester fibrene mod rigtigt vejr og rigtigt slid, stiller vores leverandører de svære spørgsmål og siger nej til materialer, der ser godt ud i et katalog, men ikke holder i længden.',
			'Her er de materialer, vi stoler på – og hvad de hver især er gode til.',
		],
	},
	showcase: {
		headline: 'Kvalitetsmaterialer, valgt med omhu',
		intro: 'Fibrene og finishen bag vores tøj.',
		materials: ['Organic cotton', 'Merino wool', 'Linen', 'Recycled polyester', 'Silk', 'Waterproof membrane'],
	},
	criteria: {
		headline: 'Sådan vælger vi et materiale',
		caption: 'En ny strik bliver testet i studiet',
		paragraphs: [
			'Vi stiller fire spørgsmål til hvert eneste materiale. Føles det godt mod huden? Holder det? Kan det repareres og plejes ordentligt? Og kan vi ærligt fortælle dig, hvor det kommer fra?',
			'Hvis svaret på bare ét af dem er nej, kommer det ikke med i en kollektion – uanset hvor godt det ser ud.',
		],
	},
	closing: {
		headline: 'Kvalitet, du kan mærke',
		paragraphs: [
			'Du finder de samme materialer – og den samme ærlighed om dem – på hver eneste produktside. Vil du vide mere, kan du læse om, hvordan vi tænker ansvar, på vores side om bæredygtighed, og under Vores historie kan du se, hvor det hele begyndte.',
		],
	},
};

const copyBySite: Record<UmbMbcsSiteCode, Record<UmbMbcsLanguage, UmbMbcsAboutUsCopy>> = {
	LO: { en: littleOnes, da: littleOnesDa },
	GU: { en: outdoorShop, da: outdoorShopDa },
};

export const getAboutUsCopy = (site: UmbMbcsSiteCode, language: UmbMbcsLanguage): UmbMbcsAboutUsCopy =>
	copyBySite[site][language];
