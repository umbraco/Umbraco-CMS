using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_19_0_0;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Migrations.Upgrade.V_19_0_0;

/// <summary>
/// Tests that <see cref="GrantDocumentBlueprintAccessToSettingsGroups" /> grants document blueprint access to
/// exactly the groups that could reach blueprints while they lived in the Settings section.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class GrantDocumentBlueprintAccessToSettingsGroupsTests : UmbracoIntegrationTest
{
    private IUserGroupService UserGroupService => GetRequiredService<IUserGroupService>();

    [Test]
    public async Task Grants_Access_To_A_Group_With_Settings_Access()
    {
        IUserGroup group = await CreateUserGroupAsync("hasSettings", Constants.Applications.Settings);

        await ExecuteMigrationAsync();

        IUserGroup? migrated = await UserGroupService.GetAsync(group.Key);
        Assert.That(migrated?.StartDocumentBlueprintId, Is.EqualTo(Constants.System.Root));
    }

    [Test]
    public async Task Does_Not_Grant_Access_To_A_Group_Without_Settings_Access()
    {
        IUserGroup group = await CreateUserGroupAsync("noSettings", Constants.Applications.Content, Constants.Applications.Library);

        await ExecuteMigrationAsync();

        IUserGroup? migrated = await UserGroupService.GetAsync(group.Key);
        Assert.That(migrated?.StartDocumentBlueprintId, Is.Null);
    }

    [Test]
    public async Task Leaves_An_Existing_Start_Node_Alone()
    {
        // Administrators are seeded with root access on a clean install, so the migration must not
        // overwrite a start node that is already set.
        IUserGroup? administrators = await UserGroupService.GetAsync(Constants.Security.AdminGroupKey);
        Assert.That(administrators?.StartDocumentBlueprintId, Is.EqualTo(Constants.System.Root));

        await ExecuteMigrationAsync();

        administrators = await UserGroupService.GetAsync(Constants.Security.AdminGroupKey);
        Assert.That(administrators?.StartDocumentBlueprintId, Is.EqualTo(Constants.System.Root));
    }

    [Test]
    public async Task Grants_The_Library_Section_To_A_Group_With_Settings_Access()
    {
        IUserGroup group = await CreateUserGroupAsync("settingsOnly", Constants.Applications.Settings);

        await ExecuteMigrationAsync();

        // The blueprint tree is reached through the Library section, so the start node is only usable
        // once the group can open that section.
        IUserGroup? migrated = await UserGroupService.GetAsync(group.Key);
        Assert.That(migrated?.StartDocumentBlueprintId, Is.EqualTo(Constants.System.Root));
        Assert.That(migrated?.AllowedSections, Has.Member(Constants.Applications.Library));
    }

    [Test]
    public async Task Succeeds_For_A_Group_That_Already_Has_The_Library_Section()
    {
        IUserGroup group = await CreateUserGroupAsync(
            "settingsAndLibrary",
            Constants.Applications.Settings,
            Constants.Applications.Library);

        await ExecuteMigrationAsync();

        IUserGroup? migrated = await UserGroupService.GetAsync(group.Key);
        Assert.That(migrated?.AllowedSections, Has.Member(Constants.Applications.Library));
    }

    [Test]
    public async Task Does_Not_Grant_The_Library_Section_To_A_Group_Without_Settings_Access()
    {
        IUserGroup group = await CreateUserGroupAsync("contentOnly", Constants.Applications.Content);

        await ExecuteMigrationAsync();

        IUserGroup? migrated = await UserGroupService.GetAsync(group.Key);
        Assert.That(migrated?.AllowedSections, Has.No.Member(Constants.Applications.Library));
    }

    private async Task<IUserGroup> CreateUserGroupAsync(string alias, params string[] allowedSections)
    {
        var userGroup = new UserGroup(ShortStringHelper)
        {
            Name = alias,
            Alias = alias,
            Icon = "icon-users",
            HasAccessToAllLanguages = true,
        };

        foreach (var allowedSection in allowedSections)
        {
            userGroup.AddAllowedSection(allowedSection);
        }

        Attempt<IUserGroup, UserGroupOperationStatus> result =
            await UserGroupService.CreateAsync(userGroup, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True, result.Status.ToString());

        return result.Result;
    }

    private async Task ExecuteMigrationAsync()
    {
        MigrationPlan plan = new MigrationPlan(nameof(GrantDocumentBlueprintAccessToSettingsGroupsTests))
            .From(string.Empty)
            .To<GrantDocumentBlueprintAccessToSettingsGroups>("done");

        var executor = new MigrationPlanExecutor(
            GetRequiredService<ICoreScopeProvider>(),
            ScopeAccessor,
            LoggerFactory,
            GetRequiredService<IMigrationBuilder>(),
            GetRequiredService<IUmbracoDatabaseFactory>(),
            new NoopDatabaseCacheRebuilder(),
            GetRequiredService<DistributedCache>(),
            Mock.Of<IKeyValueService>(),
            GetRequiredService<IServiceScopeFactory>(),
            GetRequiredService<AppCaches>(),
            GetRequiredService<IPublishedContentTypeFactory>());

        ExecutedMigrationPlan result = await executor.ExecutePlanAsync(plan, string.Empty);

        Assert.That(result.Successful, Is.True, result.Exception?.ToString());
    }

    private sealed class NoopDatabaseCacheRebuilder : IDatabaseCacheRebuilder
    {
        public Task<Attempt<DatabaseCacheRebuildResult>> RebuildAsync(bool useBackgroundThread)
            => Task.FromResult(Attempt.Succeed(DatabaseCacheRebuildResult.Success));

        public Task RebuildDatabaseCacheIfSerializerChangedAsync() => throw new NotSupportedException();
    }
}
