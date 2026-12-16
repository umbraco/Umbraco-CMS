using System.Text.RegularExpressions;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Semver;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade;

/// <summary>
/// Represents the Umbraco CMS migration plan.
/// </summary>
/// <seealso cref="Umbraco.Cms.Infrastructure.Migrations.MigrationPlan" />
public partial class UmbracoPlan : MigrationPlan
{
    [GeneratedRegex(@"V_(\d+)_(\d+)_(\d+)")]
    internal static partial Regex MigrationStepVersionRegex();

    /// <summary>
    /// Initializes a new instance of the <see cref="UmbracoPlan" /> class.
    /// </summary>
    /// <param name="umbracoVersion">The Umbraco version.</param>
    public UmbracoPlan(IUmbracoVersion umbracoVersion) // TODO (V12): Remove unused parameter
        : base(Constants.Conventions.Migrations.UmbracoUpgradePlanName)
        => DefinePlan();

    /// <inheritdoc />
    /// <remarks>
    /// This is set to the final migration state of 16.4, making that the lowest supported version to upgrade from.
    /// </remarks>
    public override string InitialState => "{6A7D3B80-8B64-4E41-A7C0-02EC39336E97}";

    /// <summary>
    /// Gets the semantic version corresponding to <see cref="InitialState"/>.
    /// </summary>
    /// <remarks>
    /// Keep in sync with <see cref="InitialState"/> whenever the lowest supported upgrade version changes.
    /// </remarks>
    private static SemVersion InitialStateVersion { get; } = new(16, 4, 0);

    /// <summary>
    /// Defines the plan.
    /// </summary>
    /// <remarks>
    /// This is virtual for testing purposes.
    /// </remarks>
    protected virtual void DefinePlan()
    {
        // Please take great care when modifying the plan!
        //
        // Creating a migration: append the migration to the main chain, using a new GUID.
        //
        // If the new migration causes a merge conflict, because someone else also added another
        // new migration, you NEED to fix the conflict by providing one default path, and paths
        // out of the conflict states, eg:
        //
        // From("state-1")
        // To<ChangeA>("state-a")
        // To<ChangeB>("state-b") // Some might already be in this state, without having applied ChangeA
        //
        // From("state-1")
        //   .Merge()
        //     .To<ChangeA>("state-a")
        //   .With()
        //     .To<ChangeB>("state-b")
        //   .As("state-2");
        //
        // Merging a migration UP into an already-released version line: it lands here in namespace order,
        // BEFORE that line's own migrations, so sites already on that line skip it (they only walk forward).
        // Re-apply it at the END of the plan as an empty subclass of the original, in the new version's
        // namespace. See V_18_1_0.AddContentTypeIdIndexForContent and the Migration Edge Cases in CLAUDE.md.

        From(InitialState);

        // To 17.0.0
        To<V_17_0_0.AddGuidsToAuditEntries>("{17D5F6CA-CEB8-462A-AF86-4B9C3BF91CF1}");
        To<V_17_0_0.MigrateCheckboxListDataTypesAndPropertyData>("{EB1E50B7-CD5E-4B6B-B307-36237DD2C506}");
        To<V_17_0_0.SetDateDefaultsToUtcNow>("{1847C7FF-B021-44EB-BEB0-A77A4376A6F2}");
        To<V_17_0_0.MigrateSystemDatesToUtc>("{7208B20D-6BFC-472E-9374-85EEA817B27D}");
        To<V_17_0_0.AddDistributedJobLock>("{263075BF-F18A-480D-92B4-4947D2EAB772}");
        To<V_17_0_0.AddLastSyncedTable>("26179D88-58CE-4C92-B4A4-3CBA6E7188AC");
        To<V_17_0_0.EnsureDefaultMediaFolderHasDefaultCollection>("{8B2C830A-4FFB-4433-8337-8649B0BF52C8}");
        To<V_17_0_0.InvalidateBackofficeUserAccess>("{1C38D589-26BB-4A46-9ABE-E4A0DF548A87}");

        // To 17.0.1
        To<V_17_0_1.EnsureUmbracoPropertyDataColumnCasing>("{BE5CA411-E12D-4455-A59E-F12A669E5363}");

        // To 17.1.0
        To<V_17_1_0.ChangeValidationRegExpToNvarcharMax>("{1CE2E78B-E736-45D8-97A2-CE3EF2F31BCD}");

        // To 17.2.0
        To<V_17_2_0.AddDescriptionToUserGroup>("{F1A2B3C4-D5E6-4789-ABCD-1234567890AB}");
        To<V_17_2_0.AddDocumentUrlAlias>("{A7B8C9D0-E1F2-4A5B-8C7D-9E0F1A2B3C4D}");

        // To 17.3.0
        To<V_17_3_0.IncreaseSizeOfLongRunningOperationTypeColumn>("{B2F4A1C3-8D5E-4F6A-9B7C-3E1D2A4F5B6C}");
        To<V_17_3_0.RetrustForeignKeyAndCheckConstraints>("{0638E0E0-D914-4ACA-8A4B-9551A3AAB91F}");
        To<V_17_3_0.RebuildHybridCache>("{E4A7C2D1-5F38-4B96-A1D3-8E2F6C9B0A74}");
        To<V_17_3_0.OptimizeInvariantUrlRecords>("{B8C9D0E1-F2A3-4B5C-8D7E-9F0A1B2C3D4E}");
        To<V_17_3_0.AddSortableValueToPropertyData>("{9DBDB5CD-8679-4BB0-BF83-E8D508073CE0}");
        To<V_17_3_0.PopulateSortableValueForDatePropertyData>("{6748CB56-CC16-49F0-BA91-B8ECE31BF456}");

        // To 17.4.0
        To<V_17_4_0.AddContentVersionDateIndex>("{D4E5F6A7-B8C9-4D0E-A1F2-3B4C5D6E7F80}");
        To<V_17_4_0.AddDimensionsToSvg>("{72970B86-59D8-403C-B322-FFF43F9DB199}");
        To<V_17_4_0.AddExternalMemberTables>("{D7E8F9A0-B1C2-4D3E-A5F6-7890ABCDEF12}");
        To<V_17_4_0.FixLabelDataTypeDbTypeFromConfiguration>("{3F9B6A1C-7D84-4E2B-9C15-6A2E8F3D5B47}");

        // To 17.6.0
        To<V_17_6_0.AddContentTypeIdIndexForContent>("{3A1A8047-74AE-491A-B2C4-0BAE4A1289EC}");

        // To 17.10.0
        To<V_17_10_0.RepairDocumentUrlSegmentsAndAliases>("{5B8E2C47-91D3-4A6F-B2E8-7C1D0F3A9E54}");

        // To 18.0.0
        To<V_18_0_0.AddElementContainerPermissions>("{D00BB11A-DDF8-47C4-B58E-150C123BB3BB}");
        To<V_18_0_0.MigrateSingleBlockListDataTypes>("{74332C49-B279-4945-8943-F8F00B1F5949}");
        To<V_18_0_0.AddElementSectionForAdmins>("{6FE4656E-8B8D-452F-AE2A-438A615B61BC}");

        // To 18.1.0
        // Re-run of the 17.6 index migration: it sits earlier in the chain than the final 18.0 state,
        // so sites already on 18.0.x skipped it. Idempotent, so other upgrade paths are unaffected.
        To<V_18_1_0.AddContentTypeIdIndexForContent>("{AE533AF6-4611-4E25-AA4D-89AEFA468E79}");

        // To 18.5.0
        To<V_18_5_0.RepairDocumentUrlSegmentsAndAliases>("{2156143B-68FA-4A60-96DF-044BEE4C9A3A}");

        // To 19.0.0
        To<V_19_0_0.AddExternalBlockElementRelationType>("{2D8F1B6E-4C3A-4E7D-9A1B-5F0C7E2D8A93}");
        To<V_19_0_0.AddIndexDocumentTable>("{8A5C1B2E-4F6D-4E1A-9C3B-D2E7F0A16C54}");
        To<V_19_0_0.RemoveLegacyExamineIndexFiles>("{6F1A9C3D-2B4E-4F7A-8C1D-9E3F5A7B2C60}");
        To<V_19_0_0.RemoveUserGroupDefaultPermissionsColumn>("{B7E3D2A1-6C4F-4A8E-9D2B-3F1C5E7A9B04}");
        To<V_19_0_0.MigrateTypedLabelDataTypes>("{D5F54DD5-A01E-4CB9-A34D-D078BA571C17}");
        To<V_19_0_0.MigrateRangeSliderDataTypes>("{97463AFC-D1AB-4D31-9001-2061DBEDE25D}");
        To<V_19_0_0.MigrateSingleMediaPickerDataTypes>("{B84A1E90-9F3C-4C1F-9E51-3A2D7C4F8B16}");
        To<V_19_0_0.MigrateSingleUrlPickerDataTypes>("{4E0B7D51-6C89-4A3F-B1D2-7F5A9E30C48B}");
        To<V_19_0_0.MigrateSingleDropDownDataTypes>("{A21C6F84-3B5D-4E92-8C07-1D4F6B8A5E30}");
        To<V_19_0_0.AddHasAccessToInvariantForVariantToUserGroup>("{B2C4E7A8-9F31-4D56-8E7B-C1A2F3D4E5F6}");
        To<V_19_0_0.GrantDocumentBlueprintAccessToSettingsGroups>("{E973CB74-26BC-4092-AA46-01FE48301E29}");
        To<V_19_0_0.MigrateMultiUrlPickerMinMaxToRange>("{B1E4A7C2-3F5D-4A98-9C1E-0D2F6B7A81C4}");
        To<V_19_0_0.MigrateMultiNodeTreePickerMinMaxToRange>("{C2F5B8D3-4A6E-4BA9-8D2F-1E3A7C8B92D5}");
        To<V_19_0_0.MigrateMultipleTextStringMinMaxToRange>("{D3A6C9E4-5B7F-4CBA-9E30-2F4B8D9CA3E6}");
        To<V_19_0_0.MigrateIntegerMinMaxToRange>("{E4B7DAF5-6C80-4DCB-8F41-3A5C9EADB4F7}");
        To<V_19_0_0.MigrateDecimalMinMaxToRange>("{F5C8EB06-7D91-4EDC-9052-4B6DAFBEC508}");
        To<V_19_0_0.MigrateSliderMinMaxToRange>("{06D9FC17-8EA2-4FED-A163-5C7EB0CFD619}");
        To<V_19_0_0.MigrateBlockGridAreaMinMaxToRange>("{17EA0D28-9FB3-40FE-B274-6D8FC1D0E72A}");
        To<V_19_0_0.AddIndexDocumentKeyPublishedIndex>("{5B9D3E71-C4A2-4F86-B0E5-7A1C2D8F4963}");

        // To 19.1.0
        To<V_19_1_0.RepairDocumentUrlSegmentsAndAliases>("{13E3D2F2-3925-4E1C-94FF-16C1096AB159}");

        // To EFCore
        To<V_18_0_0.AddWebhookDto>("{F3CC0076-0692-41E5-9B2B-C58D46E556D4}");
        To<V_18_0_0.AddLastSyncedDto>("{5CFD4E2B-4024-42FE-9C70-295D0141ECAF}");
        To<V_18_0_0.AddKeyValueDto>("{ABDB0A9C-7476-4E00-B4C2-638FDF347AA0}");
        To<V_18_0_0.AddSqliteCollation>("{E4F5A6B7-C8D9-4E0F-A1B2-C3D4E5F6A7B8}");
        To<V_18_0_0.AddLanguageKeyColumn>("{A1B2C3D4-E5F6-7890-ABCD-EF1234567890}");
        To<V_18_0_0.AddLanguageDto>("{9880258E-834C-452D-A915-400D03BF9C41}");
        To<V_18_0_0.AddDomainKeyColumn>("{B7E4F2A1-3C5D-4E6F-8A9B-0C1D2E3F4A5B}");
        To<V_18_0_0.AddAuditDtos>("{2A1B0EAD-105F-4AB7-A033-17EE8E8E7357}");
        To<V_18_0_0.AddLongRunningOperationDto>("{DED2564D-59CD-4C75-8639-6A24D69E63DC}");
        To<V_18_0_0.AddRelationDtos>("{C8E2F7B4-5D3A-4F61-9E8C-1A2B3C4D5E6F}");
        To<V_18_0_0.AddContentVersionCleanupPolicyDto>("{E3F7A9B2-1C4D-4E8F-A7B6-5C9D0E1F2A3B}");
        To<V_18_0_0.AddPublicAccessDto>("{58DA5EFB-8C47-4B51-BCFF-576CEACD202F}");
        To<V_18_0_0.AddDistributedJobDto>("{62FE7B44-AA9A-4B2F-8ECF-263E4E6C2AFA}");
        To<V_18_0_0.AddConsentDto>("{34EEA465-0378-4319-85B7-DBD2C7613741}");
        To<V_18_0_0.AddContentTypeDtos>("{56319F0E-879F-43DE-9865-3B85A63D3C5B}");
        To<V_18_0_0.AddMemberPropertyTypeDto>("{11905736-2BC5-492C-8DCA-17500E774855}");
        To<V_18_0_0.AddRedirectUrlDto>("{72B8BF0F-28C1-4FE3-ABD7-122D5E962C1C}");
        To<V_19_0_0.ReconcileDocumentRepositoryModel>("{740529F1-B2FF-44C6-B4F8-5EA30D400C8A}");
        To<V_19_0_0.AddTemplateDto>("{F1A0FF0C-3BFB-462D-A387-99913767AF9E}");
        To<V_19_0_0.RemoveUserGroupDefaultPermissionsFromModel>("{F6C49C99-3805-4ED8-AA5B-39937DC4081C}");
        To<V_19_0_0.AddHasAccessToInvariantForVariantToModel>("{A08A7C9C-2EDD-4457-8C9F-9D1EAF4FB325}");
        To<V_19_0_0.AddElementDtos>("{1EC33267-3D0C-4D67-BC41-5AA5D0DFF3F2}");
        To<V_19_0_0.AddIncludeInvariantForVariantToContentScheduleModel>("{20E34D98-66A1-41EB-91E9-11CE6BF334C6}");
        To<V_19_0_0.AddMediaVersionDto>("{1F12CD86-1168-48C2-8B75-B88636A14A33}");
        To<V_19_0_0.RemoveUniqueIndexFilters>("{F56064DD-FD38-47DE-A1A5-1475778BD917}");
        To<V_19_0_0.AddMemberDtos>("{EFBAA059-AB67-438D-BF2B-4D5460BF80D6}");
    }

    /// <summary>
    ///     Resolves the semantic version corresponding to a migration state in this plan.
    /// </summary>
    /// <remarks>
    ///     Walks the transition chain from <see cref="MigrationPlan.InitialState"/> and extracts version
    ///     numbers from migration type namespaces (convention: <c>V_{major}_{minor}_{patch}</c>).
    /// </remarks>
    /// <param name="state">The migration state to resolve.</param>
    /// <returns>The semantic version for the state, or <c>null</c> if the state is not found.</returns>
    public SemVersion? GetVersionForState(string? state)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            return null;
        }

        SemVersion? trackedVersion = InitialStateVersion;
        var current = InitialState;

        if (string.Equals(current, state, StringComparison.OrdinalIgnoreCase))
        {
            return InitialStateVersion;
        }

        while (Transitions.TryGetValue(current, out Transition? transition) && transition is not null)
        {
            Match match = MigrationStepVersionRegex().Match(transition.MigrationType.Namespace ?? string.Empty);
            if (match.Success)
            {
                trackedVersion = new SemVersion(
                    int.Parse(match.Groups[1].ValueSpan),
                    int.Parse(match.Groups[2].ValueSpan),
                    int.Parse(match.Groups[3].ValueSpan));
            }

            if (string.Equals(transition.TargetState, state, StringComparison.OrdinalIgnoreCase))
            {
                return trackedVersion;
            }

            current = transition.TargetState;
        }

        return null;
    }
}
