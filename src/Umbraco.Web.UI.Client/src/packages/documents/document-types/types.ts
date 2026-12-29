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
	/** Keeps every version, whatever the rules say. */
	preventCleanup: boolean;
	/** @deprecated Use `keepWithin` instead. Scheduled for removal in Umbraco 21. */
	keepAllVersionsNewerThanDays?: number | null;
	/** @deprecated Use `keepWithinDaily` instead. Scheduled for removal in Umbraco 21. */
	keepLatestVersionPerDayForDays?: number | null;
	/** The number of newest versions to keep. `null` inherits, `0` is off and `-1` keeps all. */
	keepLast?: number | null;
	/** The number of hours to keep the newest version of. `null` inherits, `0` is off and `-1` keeps all. */
	keepHourly?: number | null;
	/** The number of days to keep the newest version of. `null` inherits, `0` is off and `-1` keeps all. */
	keepDaily?: number | null;
	/** The number of weeks to keep the newest version of. `null` inherits, `0` is off and `-1` keeps all. */
	keepWeekly?: number | null;
	/** The number of months to keep the newest version of. `null` inherits, `0` is off and `-1` keeps all. */
	keepMonthly?: number | null;
	/** The number of years to keep the newest version of. `null` inherits, `0` is off and `-1` keeps all. */
	keepYearly?: number | null;
	/** The ISO 8601 duration in which every version is kept. `null` inherits and `P0D` is off. */
	keepWithin?: string | null;
	/** The ISO 8601 duration in which the newest version of each hour is kept. `null` inherits and `P0D` is off. */
	keepWithinHourly?: string | null;
	/** The ISO 8601 duration in which the newest version of each day is kept. `null` inherits and `P0D` is off. */
	keepWithinDaily?: string | null;
	/** The ISO 8601 duration in which the newest version of each week is kept. `null` inherits and `P0D` is off. */
	keepWithinWeekly?: string | null;
	/** The ISO 8601 duration in which the newest version of each month is kept. `null` inherits and `P0D` is off. */
	keepWithinMonthly?: string | null;
	/** The ISO 8601 duration in which the newest version of each year is kept. `null` inherits and `P0D` is off. */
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
