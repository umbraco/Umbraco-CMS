import { UMB_DOCUMENT_BLUEPRINT_ENTITY_TYPE } from '../entity.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'entityItemRef',
		alias: 'Umb.EntityItemRef.DocumentBlueprint',
		name: 'Document Blueprint Entity Item Reference',
		element: () => import('./document-blueprint-item-ref.element.js'),
		forEntityTypes: [UMB_DOCUMENT_BLUEPRINT_ENTITY_TYPE],
	},
];
