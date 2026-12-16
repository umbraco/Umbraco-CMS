import type { UmbMbcsSiteCode } from './catalog.js';
import type { UmbMbcsLanguage } from './localized-text.js';

export interface UmbMbcsPageCopy {
	headline: string;
	paragraphs: Array<string>;
	aside: string;
}

interface UmbMbcsSiteVoice {
	shop: string;
	customer: string;
}

const VOICES: Record<UmbMbcsSiteCode, UmbMbcsSiteVoice> = {
	LO: { shop: 'Little Ones', customer: 'parents' },
	GU: { shop: 'The Outdoor Shop', customer: 'customers' },
};

const englishCopyFor = (site: UmbMbcsSiteCode): Record<string, UmbMbcsPageCopy> => {
	const { shop, customer } = VOICES[site];

	return {
		'New Customer': {
			headline: `Welcome to ${shop}: Where to Start`,
			paragraphs: [
				`New to ${shop}? This is the quickest way to get to know us. We make clothes that are comfortable, practical and built to be worn again and again, and we try to make choosing them as simple as possible.`,
				`Start with the size guide so the first order fits, then browse the latest arrivals. Every product page lists materials, colours and available sizes, so you can see exactly what you are getting.`,
				`If you would like a hand, our customer service team is happy to help ${customer} find the right thing, whether that is a first basic or a full new wardrobe.`,
			],
			aside: `New arrivals land every week. Come back often or sign up to hear about them first.`,
		},
		Sale: {
			headline: 'Seasonal Favourites, Lower Prices',
			paragraphs: [
				`Our sale is where last season's favourites find a new home. The clothes are the same quality as everything else in the shop, they simply make room for what comes next.`,
				`Stock is limited and popular sizes tend to go first. If something catches your eye, it is worth checking the size availability on the product page before it is gone.`,
				`Sale items follow the same care instructions and return options as everything else, so you can shop with the same confidence as always.`,
			],
			aside: `Looking for something specific? Use the filters on the product pages to narrow down by size and colour.`,
		},
		Guides: {
			headline: 'Practical Advice for Every Occasion',
			paragraphs: [
				site === 'LO'
					? `Growing children need clothes that keep up. Our guides cover the everyday questions: what size to buy, what to give as a gift, and how to dress for the season.`
					: `Good clothes are easier to choose when you know what to look for. Our guides help you find the right size and fit, so what you order is what you keep.`,
				`Each guide is written by the people who design and test our clothes, and they are updated as our collections change.`,
				`Start with the size guide if you are unsure about a fit, and come back to the others whenever you need inspiration.`,
			],
			aside: `Can't find the answer you need? Customer service is only a message away.`,
		},
		'Customer Service': {
			headline: 'Self-Service & Solutions',
			paragraphs: [
				`Most questions about an order can be answered in a minute. Here you will find how shipping works, how to return or exchange something, and which payment options are available.`,
				`Start with the topic that matches your question. The frequently asked questions cover everything from tracking a parcel to caring for your clothes, and the answers are kept up to date.`,
				`If you cannot find what you are looking for, the contact page tells you how to reach our team by phone, email or in one of our stores.`,
			],
			aside: `Opening hours and contact details are on the contact page.`,
		},
		'About Us': {
			headline: 'Designed to Last, Made with Care',
			paragraphs: [
				`${shop} started with a simple idea: clothes should be made well enough to be worn for years, not weeks. We design in Denmark and work with carefully chosen partners who share that view.`,
				`We pay attention to materials, fit and finish, and we are open about where and how our clothes are made. Our sustainability page explains our goals and the progress we have made so far.`,
				`Behind the brand is a team of designers, buyers and store staff who care about the same thing you do: getting dressed should be easy, comfortable and a little bit enjoyable.`,
			],
			aside: `Curious about working with us? Have a look at the open positions under Careers.`,
		},
		'My Account': {
			headline: 'Your Orders, Wishlist & Details',
			paragraphs: [
				`Your account keeps everything in one place. Follow your orders from confirmation to delivery, and look back at what you have bought before.`,
				`Save items to your wishlist to come back to later, and keep your delivery addresses up to date so checkout takes seconds.`,
				`You decide what we know about you. Your details are used only to process your orders and to improve your experience.`,
			],
			aside: `Need to change something on an order? Contact customer service as soon as you can.`,
		},
		Basket: {
			headline: 'Review Your Order Before Checkout',
			paragraphs: [
				`Your basket shows everything you have chosen, with sizes, colours and quantities. Take a moment to check that it all looks right before you continue.`,
				`You can change quantities or remove items at any time. Delivery options and payment methods are shown at checkout, before you confirm the order.`,
				`When you have placed your order, you will get a confirmation by email with everything you need to follow it.`,
			],
			aside: `Items in your basket are not reserved until the order is placed.`,
		},
		Legal: {
			headline: 'Terms, Privacy & Cookies',
			paragraphs: [
				`This section collects the documents that describe how ${shop} works with you. They are written to be read, so we keep the language as plain as the subject allows.`,
				`The terms and conditions describe what you can expect when you shop with us. The privacy policy explains which personal data we collect, why we collect it and what your rights are under the GDPR.`,
				`The cookie policy describes which cookies we use on the website and how you can change your choices at any time.`,
			],
			aside: `Questions about your data? Contact us and we will help.`,
		},
		Lookbook: {
			headline: 'Outfits for the Season Ahead',
			paragraphs: [
				`The lookbook shows how our pieces work together, from the first cold morning to a weekend away. It is meant as inspiration rather than a rulebook.`,
				`Each edit is built around a few core pieces in a limited palette, so they can be mixed and worn in many ways.`,
				`Every look links back to the products, so you can see materials and sizes for anything that catches your eye.`,
			],
			aside: `New looks are added with each season.`,
		},
		'Repair Service': {
			headline: 'Repair, Don’t Replace',
			paragraphs: [
				`A good jacket or a favourite sweater should not end up in a drawer because of a broken zip or a worn elbow. Our repair service gives well-made clothes a longer life.`,
				`Book a repair online, send your garment in or hand it in at one of our stores, and our tailors will take care of the rest. The care instructions explain how to look after your clothes between repairs.`,
				`Our lifetime guarantee describes what is covered and how to use it.`,
			],
			aside: `Not sure if something can be repaired? Ask us before you give up on it.`,
		},
	};
};

const DANISH_VOICES: Record<UmbMbcsSiteCode, UmbMbcsSiteVoice> = {
	LO: { shop: 'Little Ones', customer: 'forældre' },
	GU: { shop: 'The Outdoor Shop', customer: 'kunder' },
};

/** Danish copy keyed by the English page name, with the same shape as the English copy. */
const danishCopyFor = (site: UmbMbcsSiteCode): Record<string, UmbMbcsPageCopy> => {
	const { shop, customer } = DANISH_VOICES[site];

	return {
		'New Customer': {
			headline: `Velkommen til ${shop}: Her starter du`,
			paragraphs: [
				`Er du ny hos ${shop}? Her lærer du os hurtigst at kende. Vi laver tøj, der er behageligt, praktisk og lavet til at blive brugt igen og igen, og vi gør det så nemt som muligt for dig at vælge det rigtige.`,
				`Start med størrelsesguiden, så den første ordre passer, og kig så på nyhederne. På hver produktside kan du se materialer, farver og tilgængelige størrelser, så du ved præcis, hvad du får.`,
				`Har du brug for en hånd, hjælper vores kundeservice gerne ${customer} med at finde det rigtige, uanset om det er den første basisdel eller en helt ny garderobe.`,
			],
			aside: `Der kommer nyheder hver uge. Kig forbi ofte, eller tilmeld dig, så du hører om dem først.`,
		},
		Sale: {
			headline: 'Sæsonens favoritter til lavere priser',
			paragraphs: [
				`I vores udsalg finder sidste sæsons favoritter et nyt hjem. Tøjet har samme kvalitet som alt andet i butikken, det skal bare gøre plads til det, der kommer.`,
				`Der er begrænset lager, og de populære størrelser forsvinder ofte først. Har du fået øje på noget, så tjek størrelserne på produktsiden, før det er væk.`,
				`Udsalgsvarer har de samme vaskeanvisninger og returmuligheder som alt andet, så du kan handle lige så trygt som altid.`,
			],
			aside: `Leder du efter noget bestemt? Brug filtrene på produktsiderne til at vælge størrelse og farve.`,
		},
		Guides: {
			headline: 'Gode råd til enhver anledning',
			paragraphs: [
				site === 'LO'
					? `Børn i vækst har brug for tøj, der kan følge med. Vores guides svarer på de spørgsmål, der fylder i hverdagen: hvilken størrelse du skal købe, hvad du kan give i gave, og hvordan du klæder barnet på efter årstiden.`
					: `Det er nemmere at vælge godt tøj, når du ved, hvad du skal kigge efter. Vores guides hjælper dig med at finde den rigtige størrelse og pasform, så du beholder det, du bestiller.`,
				`Hver guide er skrevet af dem, der designer og tester vores tøj, og de bliver opdateret, når kollektionerne ændrer sig.`,
				`Start med størrelsesguiden, hvis du er i tvivl om pasformen, og vend tilbage til de andre, når du mangler inspiration.`,
			],
			aside: `Kan du ikke finde svaret? Kundeservice er kun en besked væk.`,
		},
		'Customer Service': {
			headline: 'Selvbetjening og svar',
			paragraphs: [
				`De fleste spørgsmål om en ordre kan besvares på et minut. Her kan du læse, hvordan levering fungerer, hvordan du returnerer eller bytter en vare, og hvilke betalingsmuligheder der er.`,
				`Start med det emne, der passer til dit spørgsmål. Ofte stillede spørgsmål dækker alt fra at følge en pakke til at passe på dit tøj, og svarene bliver løbende opdateret.`,
				`Finder du ikke det, du leder efter, kan du på kontaktsiden se, hvordan du fanger os på telefon, e-mail eller i en af vores butikker.`,
			],
			aside: `Åbningstider og kontaktoplysninger finder du på kontaktsiden.`,
		},
		'About Us': {
			headline: 'Designet til at holde, lavet med omhu',
			paragraphs: [
				`${shop} begyndte med en enkel idé: Tøj skal være så godt lavet, at det kan bruges i årevis, ikke bare i et par uger. Vi designer i Danmark og arbejder sammen med nøje udvalgte partnere, der deler det syn.`,
				`Vi går op i materialer, pasform og finish, og vi fortæller åbent om, hvor og hvordan vores tøj bliver lavet. På siden om bæredygtighed kan du læse om vores mål, og hvor langt vi er nået.`,
				`Bag brandet står et hold af designere, indkøbere og butiksansatte, der går op i det samme som dig: Det skal være nemt, behageligt og lidt sjovt at klæde sig på.`,
			],
			aside: `Kunne du tænke dig at arbejde hos os? Se de ledige stillinger under Job.`,
		},
		'My Account': {
			headline: 'Dine ordrer, din ønskeliste og dine oplysninger',
			paragraphs: [
				`Din konto samler det hele ét sted. Følg dine ordrer fra bekræftelse til levering, og se tilbage på det, du har købt før.`,
				`Gem varer på din ønskeliste til senere, og hold dine leveringsadresser opdateret, så du er igennem kassen på få sekunder.`,
				`Du bestemmer selv, hvad vi ved om dig. Dine oplysninger bruges kun til at behandle dine ordrer og gøre din oplevelse bedre.`,
			],
			aside: `Skal du ændre noget i en ordre? Kontakt kundeservice så hurtigt som muligt.`,
		},
		Basket: {
			headline: 'Tjek din ordre, før du går til kassen',
			paragraphs: [
				`I kurven kan du se alt det, du har valgt, med størrelser, farver og antal. Brug et øjeblik på at tjekke, at det hele ser rigtigt ud, før du går videre.`,
				`Du kan til enhver tid ændre antal eller fjerne varer. Leveringsmuligheder og betalingsmetoder vises ved kassen, før du bekræfter ordren.`,
				`Når du har afgivet din ordre, får du en bekræftelse på e-mail med alt, hvad du skal bruge for at følge den.`,
			],
			aside: `Varerne i din kurv er ikke reserveret, før ordren er afgivet.`,
		},
		Legal: {
			headline: 'Handelsbetingelser, privatliv og cookies',
			paragraphs: [
				`Her har vi samlet de dokumenter, der beskriver, hvordan ${shop} arbejder sammen med dig. De er skrevet til at blive læst, så vi holder sproget så enkelt, som emnet tillader.`,
				`Handelsbetingelserne beskriver, hvad du kan forvente, når du handler hos os. Privatlivspolitikken forklarer, hvilke personoplysninger vi indsamler, hvorfor vi gør det, og hvilke rettigheder du har efter databeskyttelsesforordningen (GDPR).`,
				`Cookiepolitikken beskriver, hvilke cookies vi bruger på hjemmesiden, og hvordan du til enhver tid kan ændre dine valg.`,
			],
			aside: `Spørgsmål om dine data? Kontakt os, så hjælper vi dig.`,
		},
		Lookbook: {
			headline: 'Outfits til den kommende sæson',
			paragraphs: [
				`Lookbooken viser, hvordan vores styles spiller sammen, fra den første kolde morgen til en weekend væk. Tænk på den som inspiration og ikke som en regelbog.`,
				`Hvert udvalg er bygget op om nogle få basisdele i en enkel farvepalet, så de kan kombineres og bruges på mange måder.`,
				`Hvert look linker tilbage til produkterne, så du kan se materialer og størrelser på alt, der fanger dit blik.`,
			],
			aside: `Der kommer nye looks til hver sæson.`,
		},
		'Repair Service': {
			headline: 'Reparér i stedet for at købe nyt',
			paragraphs: [
				`En god jakke eller en yndlingssweater skal ikke ende i skuffen på grund af en ødelagt lynlås eller en slidt albue. Med vores reparationsservice får godt tøj et længere liv.`,
				`Book en reparation online, send tøjet til os, eller aflever det i en af vores butikker, så klarer vores skræddere resten. Vaskeanvisningerne forklarer, hvordan du passer på dit tøj mellem reparationerne.`,
				`Vores livstidsgaranti beskriver, hvad den dækker, og hvordan du bruger den.`,
			],
			aside: `Er du i tvivl om, hvorvidt noget kan repareres? Spørg os, før du giver op.`,
		},
	};
};

const COPY_BUILDERS: Record<UmbMbcsLanguage, (site: UmbMbcsSiteCode) => Record<string, UmbMbcsPageCopy>> = {
	en: englishCopyFor,
	da: danishCopyFor,
};

/** Looks up a page's copy by its English page name. */
export const getPageCopy = (
	site: UmbMbcsSiteCode,
	pageName: string,
	language: UmbMbcsLanguage,
): UmbMbcsPageCopy | undefined => COPY_BUILDERS[language](site)[pageName];
