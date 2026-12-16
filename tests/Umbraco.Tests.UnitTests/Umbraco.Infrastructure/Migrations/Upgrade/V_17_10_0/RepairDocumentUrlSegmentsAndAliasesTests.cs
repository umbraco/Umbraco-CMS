// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_17_10_0;
using Umbraco.Cms.Infrastructure.Persistence;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Migrations.Upgrade.V_17_10_0;

/// <summary>
/// The migration is included in the migration plans of more than one major version, so a database can pass through it
/// more than once; it must request the repair only the first time.
/// </summary>
[TestFixture]
public class RepairDocumentUrlSegmentsAndAliasesTests
{
    [Test]
    public async Task FirstRun_RequestsTheUrlSegmentRepair_AndTheAliasRebuild()
    {
        var keyValueService = new Mock<IKeyValueService>();
        keyValueService.Setup(x => x.GetValueAsync(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey)).ReturnsAsync((string?)null);

        await CreateMigration(keyValueService.Object).RunAsync();

        keyValueService.Verify(x => x.SetValueAsync(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey, bool.TrueString), Times.Once);
        keyValueService.Verify(x => x.SetValueAsync(DocumentUrlAliasService.RebuildKey, string.Empty), Times.Once);
    }

    [TestCase("True", TestName = "WhenTheRepairIsPending_RequestsNothingMore")]
    [TestCase("False", TestName = "WhenTheRepairHasRun_RequestsNothingMore")]
    public async Task LaterRun_RequestsNothing(string existingValue)
    {
        var keyValueService = new Mock<IKeyValueService>();
        keyValueService.Setup(x => x.GetValueAsync(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey)).ReturnsAsync(existingValue);

        await CreateMigration(keyValueService.Object).RunAsync();

        keyValueService.Verify(x => x.SetValueAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    private static RepairDocumentUrlSegmentsAndAliases CreateMigration(IKeyValueService keyValueService)
        => new(
            new MigrationContext(new TestPlan(), Mock.Of<IUmbracoDatabase>(), Mock.Of<ILogger<MigrationContext>>()),
            keyValueService);

    private sealed class TestPlan : MigrationPlan
    {
        public TestPlan()
            : base("Test")
        {
        }
    }
}
