import { UMB_DOCUMENT_BLUEPRINT_ENTITY_TYPE } from '../entity.js';
import type { UmbDocumentBlueprintReferenceModel } from './types.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { DocumentBlueprintReferenceResponseModel } from '@umbraco-cms/backoffice/external/backend-api';
import type { UmbDataSourceDataMapping } from '@umbraco-cms/backoffice/repository';

export class UmbDocumentBlueprintReferenceResponseManagementApiDataMapping
	extends UmbControllerBase
	implements UmbDataSourceDataMapping<DocumentBlueprintReferenceResponseModel, UmbDocumentBlueprintReferenceModel>
{
	async map(data: DocumentBlueprintReferenceResponseModel): Promise<UmbDocumentBlueprintReferenceModel> {
		return {
			documentType: {
				alias: data.documentType.alias!,
				icon: data.documentType.icon!,
				name: data.documentType.name!,
				unique: data.documentType.id,
			},
			entityType: UMB_DOCUMENT_BLUEPRINT_ENTITY_TYPE,
			name: data.name ?? '',
			unique: data.id,
		};
	}
}

export { UmbDocumentBlueprintReferenceResponseManagementApiDataMapping as api };
