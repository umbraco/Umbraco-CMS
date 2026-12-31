import type { UmbDocumentBlueprintEntityType } from '../entity.js';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';

export interface UmbDocumentBlueprintReferenceModel extends UmbEntityModel {
	entityType: UmbDocumentBlueprintEntityType;
	name: string;
	documentType: {
		alias: string;
		icon: string;
		name: string;
		unique: string;
	};
}
