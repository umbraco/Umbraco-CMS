namespace Umbraco.Cms.Persistence.EFCore.Migrations;

/// <summary>
/// Provides a base class for implementing database schema migrations using Entity Framework Core in Umbraco CMS.
/// </summary>
public enum EFCoreMigration
{
    InitialCreate = 0,
    AddOpenIddict = 1,
    UpdateOpenIddictToV5 = 2,
    UpdateOpenIddictToV7 = 3,
    AddWebhookDto = 4,
    AddLastSyncedDto = 5,
    AddKeyValueDto = 6,
    SqliteCollation = 7,
    AddLanguageDto = 8,
    AddDomainDto = 9,
    AddAuditDtos = 10,
    AddLongRunningOperationDto = 11,
    AddRelationDtos = 12,
    AddContentVersionCleanupPolicyDto = 13,
    AddPublicAccessDto = 14,
    AddDistributedJobDto = 15,
    AddConsentDto = 16,
    AddDictionaryDto = 17,
    AddContentTypeDtos = 18,
    MemberPropertyTypeToEFCore = 19,
    AddRedirectUrlDto = 20,
    ReconcileDocumentRepositoryModel = 21,
    AddTemplateDto = 22,
    RemoveUserGroupDefaultPermissionsFromModel = 23,
    AddHasAccessToInvariantForVariantToModel = 24,
    AddElementDtos = 25,
    AddIncludeInvariantForVariantToContentScheduleModel = 26,
    AddMediaVersionDto = 27,
    RemoveUniqueIndexFilters = 28,
    /// <summary>
    /// Adds the member, member group link, external member and external login tables to the model. The tables already exist, so the migration changes nothing.
    /// </summary>
    AddMemberDtos = 29,
}
