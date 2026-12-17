import type {
	// Data Type
	DataTypeItemResponseModel,
	DataTypeResponseModel,
	DataTypeTreeItemResponseModel,
	DatatypeConfigurationResponseModel,
	// Dictionary
	DictionaryItemItemResponseModel,
	DictionaryItemResponseModel,
	DictionaryOverviewResponseModel,
	DomainsResponseModel,
	NamedEntityTreeItemResponseModel,
	// Document
	DocumentConfigurationResponseModel,
	DocumentItemResponseModel,
	DocumentResponseModel,
	DocumentTreeItemResponseModel,
	// Document Blueprint
	DocumentBlueprintItemResponseModel,
	DocumentBlueprintResponseModel,
	DocumentBlueprintTreeItemResponseModel,
	// Document Type
	DocumentTypeConfigurationResponseModel,
	DocumentTypeItemResponseModel,
	DocumentTypeReferenceResponseModel,
	DocumentTypeResponseModel,
	DocumentTypeTreeItemResponseModel,
	// Element
	ElementConfigurationResponseModel,
	ElementResponseModel,
	ElementTreeItemResponseModel,
	ElementItemResponseModel,
	ElementVariantResponseModel,
	// Language
	LanguageItemResponseModel,
	LanguageResponseModel,
	// Media
	MediaConfigurationResponseModel,
	MediaItemResponseModel,
	MediaResponseModel,
	MediaTreeItemResponseModel,
	// Media Type
	MediaTypeItemResponseModel,
	MediaTypeResponseModel,
	MediaTypeTreeItemResponseModel,
	// Member
	MemberItemResponseModel,
	MemberResponseModel,
	// Member Group
	MemberGroupItemResponseModel,
	// Member Type
	MemberTypeItemResponseModel,
	MemberTypeResponseModel,
	MemberTypeTreeItemResponseModel,
	// Partial View
	FileSystemTreeItemPresentationModel,
	PartialViewItemResponseModel,
	PartialViewResponseModel,
	PartialViewSnippetResponseModel,
	// Relation
	RelationResponseModel,
	// Relation Type
	RelationTypeItemResponseModel,
	RelationTypeResponseModel,
	// Script
	ScriptItemResponseModel,
	ScriptResponseModel,
	// Segment
	SegmentResponseModel,
	// Static File
	StaticFileItemResponseModel,
	// Stylesheet
	StylesheetItemResponseModel,
	StylesheetResponseModel,
	// Template
	TemplateItemResponseModel,
	TemplateResponseModel,
	TemplateQueryResultResponseModel,
	TemplateQuerySettingsResponseModel,
	// User
	UserConfigurationResponseModel,
	UserItemResponseModel,
	UserResponseModel,
	UserTwoFactorProviderModel,
	// User Group
	UserGroupItemResponseModel,
	UserGroupResponseModel,
	// Object Type
	ObjectTypeResponseModel,
	// Log Viewer
	LogTemplateResponseModel,
	SavedLogSearchResponseModel,
	// Logs
	LogMessageResponseModel,
	// Audit Log
	AuditLogResponseModel,
	// Health Check
	HealthCheckGroupPresentationModel,
	HealthCheckGroupWithResultResponseModel,
	// Tracked Reference
	IReferenceResponseModelDefaultReferenceResponseModel,
	IReferenceResponseModelDocumentReferenceResponseModel,
	IReferenceResponseModelElementReferenceResponseModel,
	IReferenceResponseModelMediaReferenceResponseModel,
	IReferenceResponseModelMemberReferenceResponseModel,
	// News
	NewsDashboardItemResponseModel,
	// Webhook
	WebhookResponseModel,
	WebhookLogResponseModel,
	WebhookEventResponseModel,
} from '@umbraco-cms/backoffice/external/backend-api';

// ============================================================================
// Model Type Definitions
// ============================================================================

/**
 * Fields the mock DB computes from the other stored data when it builds a response, so they can never drift out of
 * sync with it.
 */
type UmbMockDerivedKey = 'hasChildren' | 'ancestors' | 'parentIsFolder';

/**
 * Strips the derived fields (and any reference field the mapper resolves from the DB it points at) from a composed
 * response model.
 */
type UmbMockStored<T, ExtraKey extends PropertyKey = never> = Omit<T, UmbMockDerivedKey | ExtraKey>;

/** A reference to a type entity. Only the id is stored; the rest (icon, collection, …) is read from the type DB. */
type UmbMockTypeReference = { id: string };

export type UmbMockDataTypeModel = UmbMockStored<
	DataTypeResponseModel & DataTypeTreeItemResponseModel & DataTypeItemResponseModel
>;

export type UmbMockDictionaryModel = UmbMockStored<
	DictionaryItemResponseModel &
		NamedEntityTreeItemResponseModel &
		DictionaryItemItemResponseModel &
		DictionaryOverviewResponseModel
>;

export type UmbMockDocumentModel = UmbMockStored<
	DocumentResponseModel & DocumentTreeItemResponseModel & DocumentItemResponseModel,
	'documentType'
> & {
	documentType: UmbMockTypeReference;
	/** Mock-only: the parent before trashing, used to restore it. Not a real response field. */
	originalParent?: { id: string } | null;
	/** Mock-only: the culture and hostnames of the document. Not a real response field. */
	domains?: DomainsResponseModel;
};

export type UmbMockDocumentBlueprintModel = UmbMockStored<
	DocumentBlueprintResponseModel & DocumentBlueprintItemResponseModel & DocumentBlueprintTreeItemResponseModel,
	'documentType'
> & { documentType: UmbMockTypeReference | null };

export type UmbMockDocumentTypeModel = UmbMockStored<
	DocumentTypeResponseModel & DocumentTypeTreeItemResponseModel & DocumentTypeItemResponseModel
>;

export type UmbMockElementModel = UmbMockStored<
	ElementResponseModel & ElementTreeItemResponseModel & ElementItemResponseModel,
	'documentType' | 'variants'
> & {
	createDate: string;
	/** `null` for a folder. */
	documentType: UmbMockTypeReference | null;
	variants: Array<ElementVariantResponseModel>;
	/** Mock-only: the parent before trashing, used to restore it. Not a real response field. */
	originalParent?: { id: string } | null;
};

export type UmbMockLanguageModel = LanguageResponseModel & LanguageItemResponseModel;

export type UmbMockMediaModel = UmbMockStored<
	MediaResponseModel & MediaTreeItemResponseModel & MediaItemResponseModel,
	'mediaType'
> & {
	mediaType: UmbMockTypeReference;
	/** Mock-only: the parent before trashing, used to restore it. Not a real response field. */
	originalParent?: { id: string } | null;
};

export type UmbMockMediaTypeModel = UmbMockStored<
	MediaTypeResponseModel & MediaTypeTreeItemResponseModel & MediaTypeItemResponseModel
>;

export type UmbMockMemberModel = UmbMockStored<MemberResponseModel & MemberItemResponseModel, 'memberType'> & {
	memberType: UmbMockTypeReference;
};

export type UmbMockMemberGroupModel = MemberGroupItemResponseModel;

export type UmbMockMemberTypeModel = UmbMockStored<
	MemberTypeResponseModel & MemberTypeTreeItemResponseModel & MemberTypeItemResponseModel
> & {
	hasListView: boolean;
};

export type UmbMockPartialViewModel = UmbMockStored<
	PartialViewResponseModel & FileSystemTreeItemPresentationModel & PartialViewItemResponseModel
>;

/** The related entities are stored by id only; their names are read from the entity's own DB. */
export type UmbMockRelationModel = Omit<RelationResponseModel, 'parent' | 'child'> & {
	parent: { id: string };
	child: { id: string };
};

/** The object types are stored by id only; their names are read from the object type DB. */
export type UmbMockRelationTypeModel = Omit<
	RelationTypeResponseModel & RelationTypeItemResponseModel,
	'parentObject' | 'childObject'
> & {
	parentObject?: { id: string } | null;
	childObject?: { id: string } | null;
};

export type UmbMockRelationTypeItemModel = RelationTypeItemResponseModel;

export type UmbMockScriptModel = UmbMockStored<
	ScriptResponseModel & FileSystemTreeItemPresentationModel & ScriptItemResponseModel
>;

export type UmbMockSegmentModel = SegmentResponseModel;

export type UmbMockStaticFileModel = UmbMockStored<StaticFileItemResponseModel & FileSystemTreeItemPresentationModel>;

export type UmbMockStylesheetModel = UmbMockStored<
	StylesheetResponseModel & FileSystemTreeItemPresentationModel & StylesheetItemResponseModel
>;

export type UmbMockTemplateModel = UmbMockStored<
	TemplateResponseModel & NamedEntityTreeItemResponseModel & TemplateItemResponseModel
>;

export type UmbMockUserModel = UserResponseModel & UserItemResponseModel;

export type UmbMockUserGroupModel = UserGroupResponseModel & UserGroupItemResponseModel;

export type UmbMockWebhookModel = WebhookResponseModel;

export type UmbMockWebhookEventModel = WebhookEventResponseModel;

export type UmbMockWebhookDeliveryModel = WebhookLogResponseModel;

export type UmbMockAuditLogModel = AuditLogResponseModel;

/**
 * Entity references are stored as the id of the referencing entity only. The name, type and state are read from the
 * entity's own DB, so the reference follows edits and deletes. `DefaultReferenceResponseModel` has no backing entity.
 */
export type UmbMockTrackedReferenceItemModel =
	| IReferenceResponseModelDefaultReferenceResponseModel
	| Pick<IReferenceResponseModelDocumentReferenceResponseModel, '$type' | 'id'>
	| Pick<IReferenceResponseModelElementReferenceResponseModel, '$type' | 'id'>
	| Pick<IReferenceResponseModelMediaReferenceResponseModel, '$type' | 'id'>
	| Pick<IReferenceResponseModelMemberReferenceResponseModel, '$type' | 'id'>;

// ============================================================================
// Log Levels Type (matches the structure in log-viewer.data.ts)
// ============================================================================

export interface UmbMockLogLevelsModel {
	total: number;
	items: Array<{
		name: string;
		level: string;
	}>;
}

// ============================================================================
// Mock Data Set Interface
// ============================================================================

/**
 * Interface describing the complete structure of a mock data set.
 * All data sets (default, test, etc.) must implement this interface.
 * All properties are optional - if not provided, they will fall back to empty arrays or default values.
 */
export interface UmbMockDataSet {
	// Core entity data arrays (all optional, defaults to empty array)
	dataType?: Array<UmbMockDataTypeModel>;
	dataTypeConfiguration?: DatatypeConfigurationResponseModel;
	dictionary?: Array<UmbMockDictionaryModel>;
	document?: Array<UmbMockDocumentModel>;
	documentConfiguration?: DocumentConfigurationResponseModel;
	documentBlueprint?: Array<UmbMockDocumentBlueprintModel>;
	documentType?: Array<UmbMockDocumentTypeModel>;
	documentTypeConfiguration?: DocumentTypeConfigurationResponseModel;
	element?: Array<UmbMockElementModel>;
	elementConfiguration?: ElementConfigurationResponseModel;
	language?: Array<UmbMockLanguageModel>;
	media?: Array<UmbMockMediaModel>;
	mediaConfiguration?: MediaConfigurationResponseModel;
	mediaType?: Array<UmbMockMediaTypeModel>;
	member?: Array<UmbMockMemberModel>;
	memberGroup?: Array<UmbMockMemberGroupModel>;
	memberType?: Array<UmbMockMemberTypeModel>;
	partialView?: Array<UmbMockPartialViewModel>;
	partialViewSnippets?: Array<PartialViewSnippetResponseModel>;
	relation?: Array<UmbMockRelationModel>;
	relationType?: Array<UmbMockRelationTypeModel>;
	script?: Array<UmbMockScriptModel>;
	segment?: Array<UmbMockSegmentModel>;
	staticFile?: Array<UmbMockStaticFileModel>;
	stylesheet?: Array<UmbMockStylesheetModel>;
	template?: Array<UmbMockTemplateModel>;
	user?: Array<UmbMockUserModel>;
	userConfiguration?: UserConfigurationResponseModel;
	userGroup?: Array<UmbMockUserGroupModel>;
	objectType?: Array<ObjectTypeResponseModel>;
	webhook?: Array<UmbMockWebhookModel>;
	webhookEvent?: Array<UmbMockWebhookEventModel>;
	webhookDelivery?: Array<UmbMockWebhookDeliveryModel>;

	// Log viewer data (optional, defaults to empty arrays/default values)
	logViewerSavedSearches?: Array<SavedLogSearchResponseModel>;
	logViewerMessageTemplates?: Array<LogTemplateResponseModel>;
	logViewerLogLevels?: UmbMockLogLevelsModel;
	logs?: Array<LogMessageResponseModel>;

	// Audit logs
	auditLogs?: Array<UmbMockAuditLogModel>;

	// Health check data
	healthGroups?: Array<HealthCheckGroupWithResultResponseModel & { name: string }>;
	healthGroupsWithoutResult?: Array<HealthCheckGroupPresentationModel>;

	// Tracked references
	trackedReferenceItems?: Array<UmbMockTrackedReferenceItemModel>;
	/** The items referencing each target, keyed by the target's id. When set, the reference endpoints use it instead of `trackedReferenceItems`. */
	referencedBy?: Record<string, Array<UmbMockTrackedReferenceItemModel>>;

	// News
	news?: Array<NewsDashboardItemResponseModel>;

	// User-specific extras
	mfaLoginProviders?: Array<UserTwoFactorProviderModel>;

	// Template-specific helpers
	templateQueryResult?: TemplateQueryResultResponseModel;
	templateQuerySettings?: TemplateQuerySettingsResponseModel;

	/** Extensions that are registered while this set is active. */
	manifests?: Array<UmbExtensionManifest>;
}

/**
 * Describes a mock data set and how to load it.
 * Each set folder exports one of these from its `manifest.ts`.
 */
export interface UmbMockSetManifest {
	alias: string;
	label: string;
	/** Icon name, as registered in the icon registry (e.g. `icon-home`). */
	icon?: string;
	/** Whether the set appears in the header app dropdown. Defaults to false. */
	visible?: boolean;
	/** Whether the current user can be switched between the users of the set from the header. Defaults to false. */
	userSwitcher?: boolean;
	/** Names of folders under `examples/` that are loaded whenever this set is active. */
	examples?: Array<string>;
	loader: () => Promise<UmbMockDataSet>;
}

// ============================================================================
// Type-safe data key mapping
// ============================================================================

/**
 * Maps string keys to their corresponding data types for type-safe getMockData()
 */
export type UmbMockDataKeyMap = {
	[K in keyof UmbMockDataSet]: UmbMockDataSet[K];
};

export type UmbMockDataKey = keyof UmbMockDataSet;
