import type { UmbMockDocumentBlueprintModel } from '../../mock-data-set.types.js';
import { PublishableVariantStateModel } from '@umbraco-cms/backoffice/external/backend-api';
import { decimalValue, textareaValue, textValue, type UmbMbcsValue } from './document-values.js';
import { CULTURES, DOCUMENT_TYPE_IDS } from './ids.js';
import { textFor, type UmbMbcsText } from './localized-text.js';

const CREATE_DATE = '2026-01-15 10:00:00';

const blueprint = (
	id: string,
	documentTypeId: string,
	name: UmbMbcsText,
	values: Array<UmbMbcsValue>,
): UmbMockDocumentBlueprintModel => ({
	id,
	documentType: { id: documentTypeId },
	isFolder: false,
	parent: null,
	name: name.en,
	variants: CULTURES.map((culture) => ({
		state: PublishableVariantStateModel.DRAFT,
		publishDate: null,
		culture,
		segment: null,
		name: textFor(name, culture),
		createDate: CREATE_DATE,
		updateDate: CREATE_DATE,
		id: `${id}-${culture}`,
		flags: [],
	})),
	values,
	flags: [],
	noAccess: false,
});

export const data: Array<UmbMockDocumentBlueprintModel> = [
	blueprint('mbcs-blueprint-product-id', DOCUMENT_TYPE_IDS.product, { en: 'New product', da: 'Nyt produkt' }, [
		...textareaValue('description', {
			en: 'Describe the fit, the material and how to care for it.',
			da: 'Beskriv pasformen, materialet og hvordan produktet skal plejes.',
		}),
		...decimalValue('price', 199),
	]),
	blueprint('mbcs-blueprint-article-id', DOCUMENT_TYPE_IDS.article, { en: 'New article', da: 'Ny artikel' }, [
		...textareaValue('teaser', {
			en: 'A short introduction to the article.',
			da: 'En kort introduktion til artiklen.',
		}),
		...textValue('author', { en: 'The shop team', da: 'Butikkens team' }),
	]),
];
