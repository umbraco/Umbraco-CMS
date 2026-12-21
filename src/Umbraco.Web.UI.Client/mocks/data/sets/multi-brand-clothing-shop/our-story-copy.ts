import type { UmbMbcsSiteCode } from './catalog.js';
import type { UmbMbcsLanguage } from './localized-text.js';

interface UmbMbcsStorySection {
	headline: string;
	paragraphs: Array<string>;
	caption: string;
}

export interface UmbMbcsOurStoryCopy {
	heroSubheadline: string;
	intro: { headline: string; paragraphs: Array<string> };
	beginning: UmbMbcsStorySection;
	design: UmbMbcsStorySection;
	timeline: { headline: string; lead: string; entries: Array<{ year: string; text: string }> };
	makers: UmbMbcsStorySection;
	values: { headline: string; paragraphs: Array<string> };
	productsLead: { headline: string; text: string };
	articlesLead: { headline: string; text: string };
	closing: { headline: string; paragraphs: Array<string> };
}

const littleOnes: UmbMbcsOurStoryCopy = {
	heroSubheadline: 'Ten years of making clothes for children who never sit still.',
	intro: {
		headline: 'Clothes that keep up with childhood',
		paragraphs: [
			'Little Ones began at a kitchen table in Copenhagen, with two parents, a pile of outgrown bodysuits and one stubborn question: why do children’s clothes so often fall apart long before children grow out of them?',
			'Ten years later, the question is still how we start every collection. We design for the way children actually live: climbing, crawling, splashing in puddles and falling asleep in the car. Everything we make has to be soft enough for the first week and strong enough for the third sibling.',
		],
	},
	beginning: {
		headline: 'How it started',
		caption: 'Where it all began',
		paragraphs: [
			'The first Little Ones collection was twelve pieces, made in small batches and sold from a simple webshop. There was no marketing budget, only parents telling other parents that the clothes were comfortable, easy to wash and still looked good after a winter of daycare.',
			'That word of mouth shaped everything that followed. We learned to listen: to the tired parent who needs a zip that works with one hand, to the toddler who refuses anything scratchy, and to the grandparent who just wants something that feels special.',
		],
	},
	design: {
		headline: 'Designed for real life',
		caption: 'Testing a new knit with our youngest panel member',
		paragraphs: [
			'Every design starts with a drawing, but it is finished by children. Our kids’ panel wears each sample for weeks before it goes into production, and their verdict is honest: if it is itchy, too tight or impossible to put on, it does not make the cut.',
			'We keep the shapes simple and the details useful. Flat seams, generous necklines, adjustable waistbands and room to grow are not features we add at the end; they are where the design begins.',
			'The prints are drawn by hand by illustrators we know personally, so the foxes, dinosaurs and stripes you see in the shop are never just a pattern from a catalogue.',
		],
	},
	timeline: {
		headline: 'Ten years, in short',
		lead: 'A few of the moments that made Little Ones what it is today.',
		entries: [
			{ year: '2016', text: 'Little Ones is founded in Copenhagen with a first collection of twelve pieces.' },
			{ year: '2018', text: 'We move to organic cotton for all our everyday basics.' },
			{ year: '2019', text: 'The first kids’ panel is formed, and testing becomes part of every design.' },
			{ year: '2021', text: 'Our first store opens in Copenhagen.' },
			{ year: '2023', text: 'The take-back programme launches, giving outgrown clothes a second life.' },
			{ year: '2024', text: 'We open in Hamburg, followed by Odense a year later.' },
			{ year: '2026', text: 'Ten years of Little Ones, and still just getting started.' },
		],
	},
	makers: {
		headline: 'Made with people we know',
		caption: 'A visit to one of our knitwear partners',
		paragraphs: [
			'We work with a small number of partners and visit them regularly. Our knitwear comes from a family-run mill in Portugal, our woven pieces from workshops we have worked with for years, and our prams suits are finished by local seamstresses.',
			'Long relationships mean we can talk openly about quality, working conditions and what can be improved. Our supplier code of conduct is public, and we would rather change a partner’s process together than simply walk away.',
		],
	},
	values: {
		headline: 'What we stand for',
		paragraphs: [
			'Quality over quantity. We make fewer styles and make them better, so that clothes can be passed on from child to child rather than ending up at the back of a drawer.',
			'Honesty about materials. Every product page tells you what the garment is made of and how to look after it, because good care is the cheapest way to make clothes last.',
			'Responsibility, step by step. We do not claim to be perfect. We set clear goals, report on our progress and keep improving, from plastic-free packaging to our decision not to take part in Black Friday.',
		],
	},
	productsLead: {
		headline: 'Pieces that carry our story',
		text: 'A few of the clothes that best show what Little Ones is about.',
	},
	articlesLead: {
		headline: 'From behind the seams',
		text: 'Read more about the people, places and processes behind our clothes.',
	},
	closing: {
		headline: 'Come and say hello',
		paragraphs: [
			'The best way to get to know Little Ones is to pick something up and feel it. You can find us in our stores in Copenhagen, Hamburg and Odense, where the team is always happy to help with sizes, gifts and questions about care.',
			'Cannot make it in? Our customer service team is only a message away, and we answer every one.',
		],
	},
};

const outdoorShop: UmbMbcsOurStoryCopy = {
	heroSubheadline: 'A decade of clothes made to be worn, repaired and worn again.',
	intro: {
		headline: 'Built for the weather, made for the long run',
		paragraphs: [
			'The Outdoor Shop started with a jacket. It was a good jacket, but after two winters the zip broke, the lining wore through and nobody could tell us how to fix it. We decided there had to be a better way to make, and look after, the things we wear.',
			'A decade on, that idea runs through everything we do. We make clothes for the Danish climate: wind off the coast, rain that comes sideways and long evenings that call for a good sweater. And we stand behind them with a repair service and a lifetime guarantee.',
		],
	},
	beginning: {
		headline: 'How it started',
		caption: 'The first collection, laid out for the lookbook',
		paragraphs: [
			'The first collection was small: a handful of knits, two jackets and a rain shell. We tested everything ourselves on hikes, bike commutes and weekend trips, and rewrote the designs every time something fell short.',
			'Early customers became our best critics. They told us which pockets were in the wrong place, which wool pilled and which colours they actually wore. Many of those conversations are still visible in today’s designs.',
		],
	},
	design: {
		headline: 'Design with restraint',
		caption: 'Fitting a new overcoat in the studio',
		paragraphs: [
			'We design in a Scandinavian spirit: simple lines, a limited palette and details that earn their place. A pocket is where your hands want it, a collar sits the way it should and nothing is there just for show.',
			'Colours are chosen to work together, so a sweater from last winter still goes with a coat from this one. That is how a wardrobe gets smaller and better at the same time.',
			'Each piece is tested for durability before it reaches the shop, from abrasion and seam strength to how a fabric behaves after fifty washes.',
		],
	},
	timeline: {
		headline: 'Ten years, in short',
		lead: 'A few of the moments that shaped The Outdoor Shop.',
		entries: [
			{ year: '2016', text: 'The Outdoor Shop is founded with a first collection of knitwear and outerwear.' },
			{ year: '2018', text: 'Our repair studio opens, and the lifetime guarantee is introduced.' },
			{ year: '2019', text: 'We start using recycled and certified materials across the range.' },
			{ year: '2021', text: 'Our first store opens in Hamburg.' },
			{ year: '2023', text: 'The first lookbook is shot on location along the Danish coast.' },
			{ year: '2025', text: 'We open stores in Copenhagen and Aalborg.' },
			{ year: '2026', text: 'Ten years in, with a repair studio that has mended thousands of garments.' },
		],
	},
	makers: {
		headline: 'Made by people we trust',
		caption: 'Inside one of our knitwear partners',
		paragraphs: [
			'Our knitwear is made in a family-run mill in Portugal, our outerwear in factories we have visited and audited, and our leather goods by craftspeople who have worked with the material for generations.',
			'We publish our supplier code of conduct and work with our partners over many years, because long relationships are the surest way to good quality and fair conditions.',
		],
	},
	values: {
		headline: 'What we stand for',
		paragraphs: [
			'Buy less, buy better. We would rather you own a few things you love and wear for years than a wardrobe you never finish.',
			'Repair before replace. Our repair studio, care guides and lifetime guarantee exist so that your clothes keep going, long after the first season.',
			'Open about what we do. From materials to certifications, we explain our choices and report on our progress, including where we still have work to do.',
		],
	},
	productsLead: {
		headline: 'Pieces that carry our story',
		text: 'A few of the clothes that best show what The Outdoor Shop is about.',
	},
	articlesLead: {
		headline: 'From behind the seams',
		text: 'Meet the people and see the processes behind what we make.',
	},
	closing: {
		headline: 'Come and say hello',
		paragraphs: [
			'The best way to understand our clothes is to try them on. Visit us in Copenhagen, Hamburg or Aalborg, where the team can help you find the right fit, or tell you how to give an old favourite a longer life.',
			'If you cannot visit, our customer service team is only a message away.',
		],
	},
};

const littleOnesDa: UmbMbcsOurStoryCopy = {
	heroSubheadline: 'Ti år med tøj til børn, der aldrig sidder stille.',
	intro: {
		headline: 'Tøj, der kan følge med barndommen',
		paragraphs: [
			'Little Ones begyndte ved et køkkenbord i København med to forældre, en bunke bodyer, der var blevet for små, og ét stædigt spørgsmål: Hvorfor går børnetøj så tit i stykker, længe før børnene vokser ud af det?',
			'Ti år senere er det stadig det spørgsmål, vi starter hver kollektion med. Vi designer til den måde, børn faktisk lever på: De klatrer, kravler, plasker i vandpytter og falder i søvn i bilen. Alt, hvad vi laver, skal være blødt nok til den første uge og stærkt nok til at gå i arv til den tredje i søskendeflokken.',
		],
	},
	beginning: {
		headline: 'Sådan begyndte det',
		caption: 'Hvor det hele begyndte',
		paragraphs: [
			'Den første Little Ones-kollektion bestod af tolv styles, syet i små serier og solgt fra en enkel webshop. Der var intet marketingbudget – kun forældre, der fortalte andre forældre, at tøjet var behageligt, nemt at vaske og stadig så godt ud efter en vinter i vuggestuen.',
			'Den mund-til-mund-omtale har præget alt, hvad der er kommet siden. Vi lærte at lytte: til den trætte forælder, der har brug for en lynlås, der kan lukkes med én hånd, til den lille, der nægter at have noget, der kradser, og til bedsteforælderen, der bare gerne vil give noget, der føles helt særligt.',
		],
	},
	design: {
		headline: 'Designet til det virkelige liv',
		caption: 'Vores yngste testpilot prøver en ny strik',
		paragraphs: [
			'Hvert design starter med en tegning, men det er børnene, der gør det færdigt. Vores børnepanel har hver prøve på i flere uger, før den går i produktion, og dommen er ærlig: Klør den, strammer den eller er den umulig at få på, ryger den ud.',
			'Vi holder snittene enkle og detaljerne brugbare. Flade sømme, rummelige halsåbninger, justerbare linninger og plads til at vokse er ikke noget, vi tilføjer til sidst – det er dér, designet begynder.',
			'Printene er håndtegnet af illustratorer, vi kender personligt, så de ræve, dinosaurer og striber, du ser i shoppen, er aldrig bare et mønster fra et katalog.',
		],
	},
	timeline: {
		headline: 'Ti år i korte træk',
		lead: 'Nogle af de øjeblikke, der har gjort Little Ones til det, vi er i dag.',
		entries: [
			{ year: '2016', text: 'Little Ones bliver grundlagt i København med en første kollektion på tolv styles.' },
			{ year: '2018', text: 'Vi skifter til økologisk bomuld i alle vores basisvarer.' },
			{ year: '2019', text: 'Det første børnepanel bliver dannet, og test bliver en fast del af hvert design.' },
			{ year: '2021', text: 'Vores første butik åbner i København.' },
			{ year: '2023', text: 'Vi lancerer vores returordning, der giver tøj, børnene er vokset ud af, et nyt liv.' },
			{ year: '2024', text: 'Vi åbner i Hamburg og året efter i Odense.' },
			{ year: '2026', text: 'Ti år med Little Ones – og vi er stadig kun lige begyndt.' },
		],
	},
	makers: {
		headline: 'Lavet sammen med folk, vi kender',
		caption: 'På besøg hos en af vores strikpartnere',
		paragraphs: [
			'Vi arbejder med et lille antal partnere og besøger dem jævnligt. Vores strik kommer fra et familiedrevet strikkeri i Portugal, vores vævede styles fra værksteder, vi har samarbejdet med i årevis, og vores køredragter bliver syet færdige af lokale syersker.',
			'Lange samarbejder betyder, at vi kan tale åbent om kvalitet, arbejdsforhold og det, der kan gøres bedre. Vores adfærdskodeks for leverandører er offentligt, og vi vil hellere ændre en partners arbejdsgange sammen med dem end bare gå vores vej.',
		],
	},
	values: {
		headline: 'Det står vi for',
		paragraphs: [
			'Kvalitet frem for kvantitet. Vi laver færre styles og gør dem bedre, så tøjet kan gå i arv fra barn til barn i stedet for at ende bagerst i skuffen.',
			'Ærlighed om materialer. På hver produktside kan du se, hvad tøjet er lavet af, og hvordan du passer på det – for god pleje er den billigste måde at få tøj til at holde.',
			'Ansvar, skridt for skridt. Vi påstår ikke, at vi er perfekte. Vi sætter klare mål, fortæller åbent om, hvor langt vi er nået, og bliver ved med at blive bedre – fra plastikfri emballage til vores beslutning om ikke at deltage i Black Friday.',
		],
	},
	productsLead: {
		headline: 'Styles, der bærer vores historie',
		text: 'Et udvalg af det tøj, der bedst viser, hvad Little Ones handler om.',
	},
	articlesLead: {
		headline: 'Bag sømmene',
		text: 'Læs mere om de mennesker, steder og processer, der ligger bag vores tøj.',
	},
	closing: {
		headline: 'Kom forbi og sig hej',
		paragraphs: [
			'Den bedste måde at lære Little Ones at kende på er at tage tøjet i hånden og mærke på det. Du finder os i vores butikker i København, Hamburg og Odense, hvor personalet altid gerne hjælper med størrelser, gaver og spørgsmål om pleje.',
			'Kan du ikke komme forbi? Vores kundeservice er kun en besked væk, og vi svarer på dem alle.',
		],
	},
};

const outdoorShopDa: UmbMbcsOurStoryCopy = {
	heroSubheadline: 'Ti år med tøj, der er lavet til at blive brugt, repareret og brugt igen.',
	intro: {
		headline: 'Bygget til vejret, lavet til at holde',
		paragraphs: [
			'The Outdoor Shop begyndte med en jakke. Det var en god jakke, men efter to vintre gik lynlåsen i stykker, foret blev slidt igennem, og ingen kunne fortælle os, hvordan den kunne repareres. Vi besluttede, at der måtte findes en bedre måde at lave – og passe på – det tøj, vi går i.',
			'Ti år senere går den tanke igen i alt, hvad vi gør. Vi laver tøj til det danske klima: blæst fra kysten, regn, der kommer fra siden, og lange aftener, der kalder på en god sweater. Og vi står ved det med en reparationsservice og livstidsgaranti.',
		],
	},
	beginning: {
		headline: 'Sådan begyndte det',
		caption: 'Den første kollektion, lagt frem til lookbooken',
		paragraphs: [
			'Den første kollektion var lille: en håndfuld strik, to jakker og en regnjakke. Vi testede det hele selv på vandreture, på cyklen til og fra arbejde og på weekendture, og vi tegnede designene om, hver gang noget ikke holdt.',
			'De første kunder blev vores bedste kritikere. De fortalte os, hvilke lommer der sad forkert, hvilken uld der fnuldrede, og hvilke farver de faktisk gik med. Mange af de samtaler kan stadig ses i vores designs i dag.',
		],
	},
	design: {
		headline: 'Design med mådehold',
		caption: 'En ny frakke bliver prøvet i studiet',
		paragraphs: [
			'Vi designer i en skandinavisk ånd: enkle linjer, en begrænset farvepalet og detaljer, der gør sig fortjent til deres plads. En lomme sidder, hvor dine hænder vil have den, en krave sidder, som den skal, og intet er der bare for syns skyld.',
			'Farverne er valgt, så de passer sammen, og en sweater fra sidste vinter går stadig fint til en frakke fra i år. Sådan bliver en garderobe både mindre og bedre på samme tid.',
			'Hvert stykke tøj bliver testet for holdbarhed, før det kommer i butikken – fra slidstyrke og sømstyrke til hvordan stoffet opfører sig efter halvtreds vaske.',
		],
	},
	timeline: {
		headline: 'Ti år i korte træk',
		lead: 'Nogle af de øjeblikke, der har formet The Outdoor Shop.',
		entries: [
			{ year: '2016', text: 'The Outdoor Shop bliver grundlagt med en første kollektion af strik og overtøj.' },
			{ year: '2018', text: 'Vores reparationsværksted åbner, og vi indfører livstidsgarantien.' },
			{ year: '2019', text: 'Vi begynder at bruge genanvendte og certificerede materialer i hele sortimentet.' },
			{ year: '2021', text: 'Vores første butik åbner i Hamburg.' },
			{ year: '2023', text: 'Den første lookbook bliver fotograferet langs den danske kyst.' },
			{ year: '2025', text: 'Vi åbner butikker i København og Aalborg.' },
			{ year: '2026', text: 'Ti år på bagen og et reparationsværksted, der har lappet tusindvis af stykker tøj.' },
		],
	},
	makers: {
		headline: 'Lavet af folk, vi stoler på',
		caption: 'Indenfor hos en af vores strikpartnere',
		paragraphs: [
			'Vores strik bliver lavet på et familiedrevet strikkeri i Portugal, vores overtøj på fabrikker, vi selv har besøgt og auditeret, og vores lædervarer af håndværkere, der har arbejdet med materialet i generationer.',
			'Vi offentliggør vores adfærdskodeks for leverandører og samarbejder med vores partnere over mange år, fordi lange samarbejder er den sikreste vej til god kvalitet og ordentlige forhold.',
		],
	},
	values: {
		headline: 'Det står vi for',
		paragraphs: [
			'Køb mindre, køb bedre. Vi vil hellere have, at du ejer få ting, du holder af og bruger i årevis, end en garderobe, du aldrig når at bruge.',
			'Reparér frem for at købe nyt. Vores reparationsværksted, plejeguides og livstidsgaranti findes, så dit tøj kan blive ved – længe efter den første sæson.',
			'Åbne om det, vi gør. Fra materialer til certificeringer forklarer vi vores valg og fortæller om, hvor langt vi er nået – også dér, hvor vi stadig har arbejde foran os.',
		],
	},
	productsLead: {
		headline: 'Styles, der bærer vores historie',
		text: 'Et udvalg af det tøj, der bedst viser, hvad The Outdoor Shop handler om.',
	},
	articlesLead: {
		headline: 'Bag sømmene',
		text: 'Mød menneskerne og se processerne bag det, vi laver.',
	},
	closing: {
		headline: 'Kom forbi og sig hej',
		paragraphs: [
			'Den bedste måde at forstå vores tøj på er at prøve det. Besøg os i København, Hamburg eller Aalborg, hvor personalet kan hjælpe dig med at finde den rette pasform – eller fortælle dig, hvordan du giver en gammel favorit et længere liv.',
			'Kan du ikke komme forbi, er vores kundeservice kun en besked væk.',
		],
	},
};

const copyBySite: Record<UmbMbcsSiteCode, Record<UmbMbcsLanguage, UmbMbcsOurStoryCopy>> = {
	LO: { en: littleOnes, da: littleOnesDa },
	GU: { en: outdoorShop, da: outdoorShopDa },
};

export const getOurStoryCopy = (site: UmbMbcsSiteCode, language: UmbMbcsLanguage): UmbMbcsOurStoryCopy =>
	copyBySite[site][language];
