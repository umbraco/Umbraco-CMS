// Copyright (c) Umbraco.
// See LICENSE for more details.

using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_17_0_0;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Tests.Common.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Migrations.Upgrade.V17_0_0;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MigrateCheckboxListDataTypesAndPropertyDataTests : DataTypeMigrationTestBase
{
    [TestCase("""{"items":["a","b"]}""")]
    [TestCase("""{"items":["a",""]}""")]
    public async Task Stores_Checkbox_List_Values_As_Text_Whatever_The_Configuration(string configJson)
    {
        var id = await CreateDataTypeWithRawConfig(Constants.PropertyEditors.Aliases.CheckBoxList, configJson);

        await RunMigration<MigrateCheckboxListDataTypesAndPropertyData>();

        Assert.Multiple(() =>
        {
            Assert.That(GetDbType(id), Is.EqualTo(nameof(ValueStorageType.Ntext)));
            Assert.That(GetRawConfigJson(id), Is.EqualTo(configJson));
        });
    }

    private string? GetDbType(int id)
    {
        using IScope scope = ScopeProvider.CreateScope();
        var dbType = scope.Database.ExecuteScalar<string>("SELECT dbType FROM umbracoDataType WHERE nodeId = @0", id);
        scope.Complete();
        return dbType;
    }

    private string? GetRawConfigJson(int id)
    {
        using IScope scope = ScopeProvider.CreateScope();
        var config = scope.Database.ExecuteScalar<string>("SELECT config FROM umbracoDataType WHERE nodeId = @0", id);
        scope.Complete();
        return config;
    }
}
