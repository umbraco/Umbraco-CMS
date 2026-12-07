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
	ElementResponseModel,
	ElementTreeItemResponseModel,
	ElementItemResponseModel,
	ElementVariantResponseModel,
	// Language
	LanguageItemResponseModel,
	LanguageResponseModel,
	// Media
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

export type UmbMockDataTypeModel = DataTypeResponseModel &
	Omit<DataTypeTreeItemResponseModel, 'parentIsFolder'> &
	DataTypeItemResponseModel;

export type UmbMockDictionaryModel = DictionaryItemResponseModel &
	NamedEntityTreeItemResponseModel &
	DictionaryItemItemResponseModel &
	DictionaryOverviewResponseModel & {
		/** Mock-only: whether the entry is a dictionary folder rather than a dictionary item. */
		isFolder?: boolean;
	};

export type UmbMockDocumentModel = DocumentResponseModel &
	DocumentTreeItemResponseModel &
	DocumentItemResponseModel & {
		/** Mock-only: the parent before trashing, used to restore it. Not a real response field. */
		originalParent?: { id: string } | null;
		/** Mock-only: the culture and hostnames of the document. Not a real response field. */
		domains?: DomainsResponseModel;
	};

export type UmbMockDocumentBlueprintModel = Omit<DocumentBlueprintResponseModel, 'documentType'> &
	Omit<DocumentBlueprintItemResponseModel, 'documentType'> &
	Omit<DocumentBlueprintTreeItemResponseModel, 'documentType' | 'parentIsFolder'> & {
		documentType: DocumentTypeReferenceResponseModel | null;
	};

export type UmbMockDocumentTypeModel = DocumentTypeResponseModel &
	Omit<DocumentTypeTreeItemResponseModel, 'parentIsFolder'> &
	DocumentTypeItemResponseModel;

export type UmbMockElementModel = Omit<ElementResponseModel, 'documentType'> &
	Omit<ElementTreeItemResponseModel, 'documentType' | 'variants' | 'parentIsFolder'> &
	Omit<ElementItemResponseModel, 'documentType' | 'variants'> & {
		ancestors: Array<{ id: string }>;
		createDate: string;
		documentType: DocumentTypeReferenceResponseModel | null;
		variants: Array<ElementVariantResponseModel>;
		/** Mock-only: the parent before trashing, used to restore it. Not a real response field. */
		originalParent?: { id: string } | null;
	};

export type UmbMockLanguageModel = LanguageResponseModel & LanguageItemResponseModel;

export type UmbMockMediaModel = MediaResponseModel &
	MediaTreeItemResponseModel &
	MediaItemResponseModel & {
		/** Mock-only: the parent before trashing, used to restore it. Not a real response field. */
		originalParent?: { id: string } | null;
	};

export type UmbMockMediaTypeModel = MediaTypeResponseModel &
	Omit<MediaTypeTreeItemResponseModel, 'parentIsFolder'> &
	MediaTypeItemResponseModel;

export type UmbMockMemberModel = MemberResponseModel & MemberItemResponseModel;

export type UmbMockMemberGroupModel = MemberGroupItemResponseModel;

export type UmbMockMemberTypeModel = MemberTypeResponseModel &
	Omit<MemberTypeTreeItemResponseModel, 'parentIsFolder'> &
	MemberTypeItemResponseModel & {
		hasListView: boolean;
	};

export type UmbMockPartialViewModel = PartialViewResponseModel &
	FileSystemTreeItemPresentationModel &
	PartialViewItemResponseModel;

export type UmbMockRelationModel = RelationResponseModel;

export type UmbMockRelationTypeModel = RelationTypeResponseModel & RelationTypeItemResponseModel;

export type UmbMockRelationTypeItemModel = RelationTypeItemResponseModel;

export type UmbMockScriptModel = ScriptResponseModel & FileSystemTreeItemPresentationModel & ScriptItemResponseModel;

export type UmbMockSegmentModel = SegmentResponseModel;

export type UmbMockStaticFileModel = StaticFileItemResponseModel & FileSystemTreeItemPresentationModel;

export type UmbMockStylesheetModel = StylesheetResponseModel &
	FileSystemTreeItemPresentationModel &
	StylesheetItemResponseModel;

export type UmbMockTemplateModel = TemplateResponseModel & NamedEntityTreeItemResponseModel & TemplateItemResponseModel;

export type UmbMockUserModel = UserResponseModel & UserItemResponseModel;

export type UmbMockUserGroupModel = UserGroupResponseModel & UserGroupItemResponseModel;

export type UmbMockWebhookModel = WebhookResponseModel;

export type UmbMockWebhookEventModel = WebhookEventResponseModel;

export type UmbMockWebhookDeliveryModel = WebhookLogResponseModel;

export type UmbMockAuditLogModel = AuditLogResponseModel;

export type UmbMockTrackedReferenceItemModel =
	| IReferenceResponseModelDefaultReferenceResponseModel
	| IReferenceResponseModelDocumentReferenceResponseModel
	| IReferenceResponseModelElementReferenceResponseModel
	| IReferenceResponseModelMediaReferenceResponseModel
	| IReferenceResponseModelMemberReferenceResponseModel;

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
	documentBlueprint?: Array<UmbMockDocumentBlueprintModel>;
	documentType?: Array<UmbMockDocumentTypeModel>;
	documentTypeConfiguration?: DocumentTypeConfigurationResponseModel;
	element?: Array<UmbMockElementModel>;
	language?: Array<UmbMockLanguageModel>;
	media?: Array<UmbMockMediaModel>;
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
