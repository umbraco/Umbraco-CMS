import type { UmbDocumentTypeEntityType } from './entity.js';
import type {
	UmbContentTypeCompositionCompatibleModel,
	UmbContentTypeCompositionReferenceModel,
	UmbContentTypeAvailableCompositionRequestModel,
	UmbContentTypeDetailModel,
} from '@umbraco-cms/backoffice/content-type';

export type * from './repository/types.js';
export type * from './tree/types.js';
export type * from './entity.js';

export interface UmbDocumentTypeDetailModel extends UmbContentTypeDetailModel {
	entityType: UmbDocumentTypeEntityType;
	allowedInLibrary: boolean;
	allowedTemplates: Array<{ id: string }>;
	defaultTemplate: { id: string } | null;
	cleanup: UmbDocumentTypeCleanupModel;
}

export type UmbDocumentTypeCleanupModel = {
	preventCleanup: boolean;
	/** @deprecated Use `keepWithin` instead. Scheduled for removal in Umbraco 21. */
	keepAllVersionsNewerThanDays?: number | null;
	/** @deprecated Use `keepWithinDaily` instead. Scheduled for removal in Umbraco 21. */
	keepLatestVersionPerDayForDays?: number | null;
	keepLast?: number | null;
	keepHourly?: number | null;
	keepDaily?: number | null;
	keepWeekly?: number | null;
	keepMonthly?: number | null;
	keepYearly?: number | null;
	keepWithin?: string | null;
	keepWithinHourly?: string | null;
	keepWithinDaily?: string | null;
	keepWithinWeekly?: string | null;
	keepWithinMonthly?: string | null;
	keepWithinYearly?: string | null;
};

export interface UmbDocumentTypeAvailableCompositionRequestModel extends UmbContentTypeAvailableCompositionRequestModel {
	isElement: boolean;
}

export type UmbDocumentTypeTemplateModel = {
	isDefault: boolean;
	alias: string;
	name: string;
};

// eslint-disable-next-line @typescript-eslint/no-empty-object-type
export interface UmbDocumentTypeCompositionCompatibleModel extends UmbContentTypeCompositionCompatibleModel {}

// eslint-disable-next-line @typescript-eslint/no-empty-object-type
export interface UmbDocumentTypeCompositionReferenceModel extends UmbContentTypeCompositionReferenceModel {}
