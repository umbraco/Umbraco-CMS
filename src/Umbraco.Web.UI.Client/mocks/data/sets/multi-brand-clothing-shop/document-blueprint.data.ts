import type { UmbMockDocumentBlueprintModel } from '../../mock-data-set.types.js';
import { PublishableVariantStateModel } from '@umbraco-cms/backoffice/external/backend-api';
import { decimalValue, textareaValue, textValue, type UmbMbcsValue } from './document-values.js';
import { CULTURES, DOCUMENT_TYPE_IDS } from './ids.js';

const CREATE_DATE = '2026-01-15 10:00:00';

const blueprint = (
	id: string,
	documentTypeId: string,
	icon: string,
	name: string,
	values: Array<UmbMbcsValue>,
): UmbMockDocumentBlueprintModel => ({
	id,
	documentType: { id: documentTypeId, icon },
	hasChildren: false,
	isFolder: false,
	parent: null,
	name,
	variants: CULTURES.map((culture) => ({
		state: PublishableVariantStateModel.DRAFT,
		publishDate: null,
		culture,
		segment: null,
		name,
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
	blueprint('mbcs-blueprint-product-id', DOCUMENT_TYPE_IDS.product, 'icon-tag', 'New product', [
		...textareaValue('description', 'Describe the fit, the material and how to care for it.'),
		...decimalValue('price', 199),
	]),
	blueprint('mbcs-blueprint-article-id', DOCUMENT_TYPE_IDS.article, 'icon-notepad', 'New article', [
		...textareaValue('teaser', 'A short introduction to the article.'),
		...textValue('author', 'The shop team'),
	]),
];
