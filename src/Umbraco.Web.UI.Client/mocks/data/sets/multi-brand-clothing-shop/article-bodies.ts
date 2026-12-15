import { escapeMarkup, rteInlineBlockTag } from './document-values.js';
import type { UmbMbcsLanguage, UmbMbcsText } from './localized-text.js';

const heading = (text: string) => `<h3>${escapeMarkup(text)}</h3>`;
const paragraph = (text: string) => `<p>${escapeMarkup(text)}</p>`;
const list = (items: Array<string>) =>
	`<ul>${items.map((item) => `<li><p>${escapeMarkup(item)}</p></li>`).join('')}</ul>`;

export const BABY_SIZES_TEASER: UmbMbcsText = {
	en: 'A size-by-size guide to baby clothes in centimetres, from 50 to 92, with tips on measuring and what to expect at every stage.',
	da: 'En guide til babytøj størrelse for størrelse i centimeter, fra 50 til 92, med tips til at måle og til, hvad du kan forvente i hver fase.',
};

const englishMarkup = ([bodysuitKey, basicKey]: Array<string>) =>
	[
		'<h2>Baby Sizes Explained: From 50 to 92 cm</h2>',
		paragraph(
			'Shopping for a baby can feel like decoding a secret language. One brand says 0–3 months, another says size 56, and a third simply says newborn. In Denmark and most of Europe, baby clothes are sized by height in centimetres, which is a much more reliable guide than age, because babies grow at their own pace.',
		),
		paragraph(
			'This guide walks through every size from 50 to 92 centimetres: roughly how old your baby will be, what to look for at each stage, and how to avoid buying clothes that are outgrown before they have been worn.',
		),
		heading('Why we size by centimetres'),
		paragraph(
			'A size 62 is made for a baby who is about 62 centimetres tall, whether that baby is three months old or five. Height tells you far more about fit than age does, which is why we list the measurement on every product page. The ages below are only a rough guide.',
		),
		heading('Sizes 50 and 56: the newborn stage'),
		paragraph(
			'Size 50 fits most newborns, and size 56 takes over after the first month or two. At this stage, softness and ease are everything. Look for gentle fabrics, flat seams that will not press on tender skin, and openings that are easy to manage during a sleepy 3 am change. Wrap fronts, envelope necklines and snap fastenings all make life simpler.',
		),
		paragraph(
			'Do not buy too much in these sizes. Many babies skip size 50 completely and move straight into 56, and growth in the first weeks can be surprisingly fast.',
		),
		heading('Sizes 62 and 68: two to six months'),
		paragraph(
			'Between roughly two and six months, babies stretch out, start to lift their heads and begin reaching for everything within range. Sizes 62 and 68 are the workhorses of this period. Bodysuits with a little stretch work best, because they stay put when your baby wriggles, and a generous neckline makes it easier to dress a baby who is starting to resist lying still.',
		),
		heading('Sizes 74 and 80: sitting, rolling and crawling'),
		paragraph(
			'From about six to twelve months, life becomes much more active. Babies sit up, roll over and start to crawl, so knees, elbows and seat take a lot of wear. Choose soft, durable fabrics that can handle regular washing, and look for trousers with a little room in the waist and an elastic or adjustable fit that moves with a growing body.',
		),
		heading('Sizes 86 and 92: the move towards toddlerhood'),
		paragraph(
			'Sizes 86 and 92 cover roughly twelve to twenty-four months, when many babies take their first steps. Fit becomes more about freedom of movement, and the wardrobe often shifts from bodysuits to simple tops and trousers. A good long-sleeve bodysuit still works well as a base layer, and a few plain T-shirts are easy to mix and match with everything else.',
		),
		`<p>${rteInlineBlockTag(bodysuitKey)}${rteInlineBlockTag(basicKey)}</p>`,
		heading('How to measure your baby'),
		paragraph(
			'If you are unsure between two sizes, a quick measurement settles it. It is easiest with a second pair of hands and a calm moment, for example after a nap.',
		),
		list([
			'Lay your baby on their back on a flat surface, with their legs relaxed and straight.',
			'Measure from the top of the head to the heel, using a soft tape measure.',
			'Compare the result with the size chart on the product page, and choose the size that matches or is the next one up.',
		]),
		heading('Between sizes and growth spurts'),
		paragraph(
			'Babies do not grow in a straight line. They can stay the same size for weeks and then shoot up almost overnight. If your baby falls between two sizes, choose the bigger one. A little room is more comfortable than a snug fit, and sleeves and legs can be folded up for a few weeks.',
		),
		paragraph(
			'Fit also depends on the garment. A close-fitting bodysuit will feel smaller than a loose sweater in the same size, and clothes in natural fibres can shrink slightly in the first wash. If you are buying ahead, the care label on each product tells you how to keep clothes in shape.',
		),
		heading('Buying for the season'),
		paragraph(
			'When you are buying ahead, think about the weather when your baby will actually wear the size. A baby born in autumn will be in size 62 and 68 through the winter, so thicker layers are worth buying in those sizes, while a spring baby will need lighter clothes at the same stage.',
		),
		paragraph(
			'Above all, keep it simple. A handful of well-fitting basics that wash well will serve you better than a wardrobe full of tiny outfits, and the sizes will be handed on to the next baby in good shape.',
		),
	].join('');

const danishMarkup = ([bodysuitKey, basicKey]: Array<string>) =>
	[
		'<h2>Babystørrelser forklaret: fra 50 til 92 cm</h2>',
		paragraph(
			'At købe tøj til en baby kan føles som at knække en hemmelig kode. Ét mærke skriver 0–3 måneder, et andet str. 56, og et tredje bare nyfødt. I Danmark og det meste af Europa måles babytøj efter højde i centimeter, og det er en langt mere pålidelig rettesnor end alder, for babyer vokser i deres eget tempo.',
		),
		paragraph(
			'Her gennemgår vi alle størrelser fra 50 til 92 cm: omtrent hvor gammel din baby er, hvad du skal kigge efter i hver fase, og hvordan du undgår at købe tøj, der er vokset fra, før det overhovedet har været i brug.',
		),
		heading('Derfor måler vi i centimeter'),
		paragraph(
			'En str. 62 er lavet til en baby, der er cirka 62 cm lang, uanset om babyen er tre eller fem måneder gammel. Højden siger meget mere om pasformen end alderen, og derfor står målet på hver eneste produktside. Alderen nedenfor er kun vejledende.',
		),
		heading('Str. 50 og 56: den nyfødte tid'),
		paragraph(
			'Str. 50 passer til de fleste nyfødte, og str. 56 tager over efter den første måned eller to. I den her fase handler det om blødhed og lethed. Kig efter bløde stoffer, flade sømme, der ikke trykker på den sarte hud, og åbninger, der er nemme at håndtere, når du skifter en søvnig baby kl. 3 om natten. Slå-om-bodyer, kuverthals og trykknapper gør livet meget nemmere.',
		),
		paragraph(
			'Køb ikke for meget i de her størrelser. Mange babyer springer str. 50 helt over og går direkte til 56, og de første uger kan de vokse overraskende hurtigt.',
		),
		heading('Str. 62 og 68: to til seks måneder'),
		paragraph(
			'Fra omkring to til seks måneder strækker babyen sig ud, begynder at løfte hovedet og rækker ud efter alt inden for rækkevidde. Str. 62 og 68 er arbejdshestene i den periode. Bodyer med lidt stræk fungerer bedst, fordi de bliver siddende, når din baby vrider sig, og en rummelig halsåbning gør det nemmere at klæde en baby på, der ikke længere gider ligge stille.',
		),
		heading('Str. 74 og 80: sidde, rulle og kravle'),
		paragraph(
			'Fra omkring seks til tolv måneder sker der meget mere. Babyen sætter sig op, ruller rundt og begynder at kravle, så knæ, albuer og numse får mange knubs. Vælg bløde, slidstærke stoffer, der kan tåle at blive vasket tit, og kig efter bukser med lidt luft i livet og elastik eller justerbar talje, der følger med en krop i vækst.',
		),
		heading('Str. 86 og 92: på vej mod tumlingealderen'),
		paragraph(
			'Str. 86 og 92 dækker cirka tolv til fireogtyve måneder, hvor mange babyer tager deres første skridt. Pasformen handler nu mere om bevægelsesfrihed, og garderoben skifter ofte fra bodyer til enkle bluser og bukser. En god langærmet body er stadig et godt inderste lag, og et par enkle T-shirts er nemme at kombinere med resten.',
		),
		`<p>${rteInlineBlockTag(bodysuitKey)}${rteInlineBlockTag(basicKey)}</p>`,
		heading('Sådan måler du din baby'),
		paragraph(
			'Er du i tvivl mellem to størrelser, afgør en hurtig måling sagen. Det er nemmest med et ekstra par hænder og et roligt øjeblik, for eksempel efter en lur.',
		),
		list([
			'Læg din baby på ryggen på et fladt underlag med afslappede, strakte ben.',
			'Mål fra toppen af hovedet til hælen med et blødt målebånd.',
			'Sammenlign resultatet med størrelsesskemaet på produktsiden, og vælg den størrelse, der passer, eller den næste op.',
		]),
		heading('Mellem to størrelser og vækstspurter'),
		paragraph(
			'Babyer vokser ikke i en lige linje. De kan have samme størrelse i ugevis og så skyde i vejret næsten fra den ene dag til den anden. Ligger din baby mellem to størrelser, så vælg den største. Lidt luft er mere behageligt end en stram pasform, og ærmer og ben kan sagtens smøges op i et par uger.',
		),
		paragraph(
			'Pasformen afhænger også af tøjet. En tætsiddende body føles mindre end en løs sweater i samme størrelse, og tøj i naturfibre kan krympe en smule i den første vask. Køber du på forhånd, kan du se på vaskemærket på hvert produkt, hvordan tøjet holder formen.',
		),
		heading('Køb efter årstiden'),
		paragraph(
			'Når du køber på forhånd, så tænk over, hvordan vejret er, når din baby faktisk skal have størrelsen på. En baby født om efteråret bruger str. 62 og 68 gennem vinteren, så det kan betale sig at købe tykkere lag i de størrelser, mens en forårsbaby skal bruge lettere tøj i samme fase.',
		),
		paragraph(
			'Hold det frem for alt enkelt. En håndfuld basisdele, der sidder godt og tåler vask, gør mere gavn end et skab fyldt med små outfits, og tøjet kan gives videre til den næste baby i god stand.',
		),
	].join('');

/** The two keys are the Organic Cotton Long-Sleeve Bodysuit teaser and the Basic Organic T-shirt teaser, in that order. */
export const babySizesMarkup = (blockKeys: Array<string>, language: UmbMbcsLanguage) =>
	language === 'da' ? danishMarkup(blockKeys) : englishMarkup(blockKeys);
