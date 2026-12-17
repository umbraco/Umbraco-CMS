import { UmbDocumentBlueprintReferenceResponseManagementApiDataMapping } from './document-blueprint-reference-response.management-api.mapping.js';
import { UMB_MANAGEMENT_API_DATA_SOURCE_ALIAS } from '@umbraco-cms/backoffice/repository';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'dataSourceDataMapping',
		alias: 'Umb.DataSourceDataMapping.ManagementApi.DocumentBlueprintReferenceResponse',
		name: 'Document Blueprint Reference Response Management Api Data Mapping',
		api: UmbDocumentBlueprintReferenceResponseManagementApiDataMapping,
		forDataSource: UMB_MANAGEMENT_API_DATA_SOURCE_ALIAS,
		forDataModel: 'DocumentBlueprintReferenceResponseModel',
	},
];
