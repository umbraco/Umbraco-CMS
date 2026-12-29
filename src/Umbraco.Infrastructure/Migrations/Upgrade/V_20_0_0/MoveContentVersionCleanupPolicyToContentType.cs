using System.Text.Json.Nodes;
using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_20_0_0;

/// <summary>
///     Moves each content type's version cleanup policy from <c>umbracoContentVersionCleanupPolicy</c> into a JSON value in
///     <c>cmsContentType.versionCleanupPolicy</c>, then drops the table.
/// </summary>
public class MoveContentVersionCleanupPolicyToContentType : AsyncMigrationBase
{
    private readonly AppCaches _appCaches;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MoveContentVersionCleanupPolicyToContentType"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    /// <param name="appCaches">The application caches.</param>
    public MoveContentVersionCleanupPolicyToContentType(IMigrationContext context, AppCaches appCaches)
        : base(context)
        => _appCaches = appCaches;

    /// <summary>
    ///     Converts a row of the legacy table to the JSON stored on the content type.
    /// </summary>
    /// <param name="row">The legacy table row.</param>
    /// <returns>The JSON for <c>cmsContentType.versionCleanupPolicy</c>.</returns>
    internal static string ToJson(LegacyContentVersionCleanupPolicyDto row)
    {
        var json = new JsonObject { ["preventCleanup"] = row.PreventCleanup };
        if (row.KeepAllVersionsNewerThanDays is int keepAll && keepAll >= 0)
        {
            json["keepWithin"] = $"P{keepAll}D";
        }

        if (row.KeepLatestVersionPerDayForDays is int keepLatest && keepLatest >= 0)
        {
            json["keepWithinDaily"] = $"P{keepLatest}D";
        }

        return json.ToJsonString();
    }

    /// <inheritdoc />
    protected override Task MigrateAsync()
    {
        if (ColumnExists(Constants.DatabaseSchema.Tables.ContentType, ContentTypeDto.VersionCleanupPolicyColumnName) is false)
        {
            AddColumn<ContentTypeDto>(Constants.DatabaseSchema.Tables.ContentType, ContentTypeDto.VersionCleanupPolicyColumnName);
        }

        if (TableExists(LegacyContentVersionCleanupPolicyDto.TableName) is false)
        {
            return Task.CompletedTask;
        }

        Sql<ISqlContext> select = Sql()
            .Select<LegacyContentVersionCleanupPolicyDto>()
            .From<LegacyContentVersionCleanupPolicyDto>();

        foreach (LegacyContentVersionCleanupPolicyDto row in Database.Fetch<LegacyContentVersionCleanupPolicyDto>(select))
        {
            Database.Execute(Sql()
                .Update<ContentTypeDto>(u => u.Set(x => x.VersionCleanupPolicy, ToJson(row)))
                .Where<ContentTypeDto>(x => x.NodeId == row.ContentTypeId));
        }

        Delete.Table(LegacyContentVersionCleanupPolicyDto.TableName).Do();

        // Content types that an earlier migration loaded don't have their policy yet.
        _appCaches.IsolatedCaches.ClearCache<IContentType>();
        return Task.CompletedTask;
    }
}
