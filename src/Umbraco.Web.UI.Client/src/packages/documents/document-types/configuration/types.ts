export interface UmbDocumentTypeConfigurationModel {
	dataTypesCanBeChanged: boolean;
	disableTemplates: boolean;
	useSegments: boolean;
	reservedFieldNames: Array<string>;
}

export type UmbDocumentTypeCleanupRulesModel = {
	preventCleanup?: boolean | null;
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

export type UmbDocumentTypeCleanupConfigurationModel = {
	enableCleanup: boolean;
	inherited: UmbDocumentTypeCleanupRulesModel;
	configured: UmbDocumentTypeCleanupRulesModel;
};
