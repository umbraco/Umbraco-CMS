import type { UmbMbcsSiteCode } from './catalog.js';
import type { UmbMbcsLanguage } from './localized-text.js';

export interface UmbMbcsSustainabilityCopy {
	heroSubheadline: string;
	intro: { headline: string; paragraphs: Array<string> };
	showcase: { headline: string; intro: string; materials: Array<string> };
	goals: { headline: string; paragraphs: Array<string>; caption: string };
	closing: { headline: string; paragraphs: Array<string> };
}

const littleOnes: UmbMbcsSustainabilityCopy = {
	heroSubheadline: 'How we try to leave a lighter footprint, one small garment at a time.',
	intro: {
		headline: 'Responsibility, step by step',
		paragraphs: [
			'Children grow quickly, and clothes that are made to be passed on are the most sustainable thing we can offer. That idea shapes how we choose materials, who we work with and how we help our clothes find a second life.',
			'We do not claim to have all the answers. What we can do is set clear goals, be open about where we stand and keep improving. This page explains the choices that matter most.',
		],
	},
	showcase: {
		headline: 'Materials we use',
		intro: 'The fibres and finishes behind our everyday clothes, and why we chose them.',
		materials: [
			'Organic cotton',
			'Merino wool',
			'Bamboo viscose',
			'Recycled polyester',
			'Linen',
			'Waterproof membrane',
		],
	},
	goals: {
		headline: 'Goals we are working towards',
		caption: 'Packing orders without plastic',
		paragraphs: [
			'Our packaging is plastic-free, and we keep working to use less of it. Our take-back programme gives outgrown clothes a second life, either with another family or as new material.',
			'We choose not to take part in Black Friday, because we would rather make fewer, better things than encourage more buying. And our supplier code of conduct is public, so you can see what we expect from the people who make our clothes.',
		],
	},
	closing: {
		headline: 'Hold us to it',
		paragraphs: [
			'Sustainability is a long road, and we expect to be asked questions along the way. If you would like to know more about a material, a supplier or a decision, get in touch. We would rather explain than guess.',
		],
	},
};

const outdoorShop: UmbMbcsSustainabilityCopy = {
	heroSubheadline: 'Clothes that last, repaired when they need it and recycled when they are done.',
	intro: {
		headline: 'Longevity first',
		paragraphs: [
			'The most sustainable garment is the one you keep wearing. That is why we start with durability: sturdy materials, careful construction and a repair service that is part of the business, not an afterthought.',
			'We try to be honest about what we know and what we are still learning. This page explains the choices that matter most, from materials to repair.',
		],
	},
	showcase: {
		headline: 'Materials we use',
		intro: 'The fibres and finishes behind our clothes, and what each one is good at.',
		materials: ['Organic cotton', 'Merino wool', 'Linen', 'Recycled polyester', 'Silk', 'Waterproof membrane'],
	},
	goals: {
		headline: 'Goals we are working towards',
		caption: 'In the repair studio',
		paragraphs: [
			'Our repair studio and lifetime guarantee exist so that clothes keep going. Our take-back programme collects what can no longer be worn, so the materials can be reused.',
			'We publish our supplier code of conduct, we choose not to take part in Black Friday, and we report on our progress, including the places where we still have work to do.',
		],
	},
	closing: {
		headline: 'Hold us to it',
		paragraphs: [
			'If you have a question about a material, a certification or a supplier, ask us. We would rather give you a straight answer than a polished one.',
		],
	},
};

const littleOnesDa: UmbMbcsSustainabilityCopy = {
	heroSubheadline: 'Sådan prøver vi at sætte et lettere aftryk – ét lille stykke tøj ad gangen.',
	intro: {
		headline: 'Ansvar, skridt for skridt',
		paragraphs: [
			'Børn vokser hurtigt, og tøj, der er lavet til at gå i arv, er det mest bæredygtige, vi kan tilbyde. Den tanke præger, hvordan vi vælger materialer, hvem vi arbejder sammen med, og hvordan vi hjælper vores tøj videre til et nyt liv.',
			'Vi påstår ikke at have alle svarene. Det, vi kan, er at sætte klare mål, være åbne om, hvor vi står, og blive ved med at blive bedre. Her kan du læse om de valg, der betyder mest.',
		],
	},
	showcase: {
		headline: 'Materialer, vi bruger',
		intro: 'Fibrene og finishen bag vores hverdagstøj – og hvorfor vi har valgt dem.',
		materials: [
			'Organic cotton',
			'Merino wool',
			'Bamboo viscose',
			'Recycled polyester',
			'Linen',
			'Waterproof membrane',
		],
	},
	goals: {
		headline: 'Mål, vi arbejder hen imod',
		caption: 'Ordrer bliver pakket uden plastik',
		paragraphs: [
			'Vores emballage er plastikfri, og vi arbejder hele tiden på at bruge mindre af den. Vores returordning giver tøj, børnene er vokset ud af, et nyt liv – enten hos en anden familie eller som nyt materiale.',
			'Vi har valgt ikke at deltage i Black Friday, fordi vi hellere vil lave færre og bedre ting end at opfordre til mere forbrug. Og vores adfærdskodeks for leverandører er offentligt, så du kan se, hvad vi forventer af dem, der syr vores tøj.',
		],
	},
	closing: {
		headline: 'Hold os op på det',
		paragraphs: [
			'Bæredygtighed er en lang vej, og vi regner med at få spørgsmål undervejs. Vil du vide mere om et materiale, en leverandør eller en beslutning, så skriv til os. Vi vil hellere forklare end gætte.',
		],
	},
};

const outdoorShopDa: UmbMbcsSustainabilityCopy = {
	heroSubheadline: 'Tøj, der holder – repareret, når det trænger, og genanvendt, når det er slidt op.',
	intro: {
		headline: 'Holdbarhed først',
		paragraphs: [
			'Det mest bæredygtige stykke tøj er det, du bliver ved med at gå i. Derfor starter vi med holdbarheden: solide materialer, omhyggelig forarbejdning og en reparationsservice, der er en del af forretningen – ikke en eftertanke.',
			'Vi prøver at være ærlige om, hvad vi ved, og hvad vi stadig er ved at lære. Her kan du læse om de valg, der betyder mest – fra materialer til reparation.',
		],
	},
	showcase: {
		headline: 'Materialer, vi bruger',
		intro: 'Fibrene og finishen bag vores tøj – og hvad hver enkelt er god til.',
		materials: ['Organic cotton', 'Merino wool', 'Linen', 'Recycled polyester', 'Silk', 'Waterproof membrane'],
	},
	goals: {
		headline: 'Mål, vi arbejder hen imod',
		caption: 'I reparationsværkstedet',
		paragraphs: [
			'Vores reparationsværksted og livstidsgaranti findes, så tøjet kan blive ved. Vores returordning samler det ind, der ikke længere kan bruges, så materialerne kan genanvendes.',
			'Vi offentliggør vores adfærdskodeks for leverandører, vi har valgt ikke at deltage i Black Friday, og vi rapporterer om vores fremskridt – også dér, hvor vi stadig har arbejde foran os.',
		],
	},
	closing: {
		headline: 'Hold os op på det',
		paragraphs: [
			'Har du spørgsmål om et materiale, en certificering eller en leverandør, så spørg os. Vi vil hellere give dig et ærligt svar end et poleret et.',
		],
	},
};

const copyBySite: Record<UmbMbcsSiteCode, Record<UmbMbcsLanguage, UmbMbcsSustainabilityCopy>> = {
	LO: { en: littleOnes, da: littleOnesDa },
	GU: { en: outdoorShop, da: outdoorShopDa },
};

export const getSustainabilityCopy = (site: UmbMbcsSiteCode, language: UmbMbcsLanguage): UmbMbcsSustainabilityCopy =>
	copyBySite[site][language];
