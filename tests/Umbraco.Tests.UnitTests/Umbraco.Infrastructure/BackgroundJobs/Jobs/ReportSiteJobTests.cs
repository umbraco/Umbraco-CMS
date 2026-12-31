// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Telemetry;
using Umbraco.Cms.Infrastructure.BackgroundJobs.Jobs;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.BackgroundJobs.Jobs;

[TestFixture]
public class ReportSiteJobTests
{
    [Test]
    public void Runs_On_All_Server_Roles_Except_Subscriber()
    {
        var sut = new ReportSiteJob(
            Mock.Of<ILogger<ReportSiteJob>>(),
            Mock.Of<ITelemetryService>(),
            Mock.Of<IJsonSerializer>(),
            Mock.Of<IHttpClientFactory>());

        // Subscribers share the environment's database, so reporting from them duplicates the environment's report.
        // Unknown stays so a server whose role can't be determined still reports.
        CollectionAssert.AreEquivalent(
            new[] { ServerRole.Single, ServerRole.SchedulingPublisher, ServerRole.Unknown },
            sut.ServerRoles);
    }
}
