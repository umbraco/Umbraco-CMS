using AutoFixture.NUnit3;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Runtime;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.BackgroundJobs.Jobs.DistributedJobs;
using Umbraco.Cms.Tests.UnitTests.AutoFixture;
using ContentVersionCleanupPolicySettings = Umbraco.Cms.Core.Configuration.Models.ContentVersionCleanupPolicySettings;

namespace Umbraco.Tests.Scheduling;

[TestFixture]
internal class ContentVersionCleanupTest
{
    [Test]
    [AutoMoqData]
    public async Task ContentVersionCleanup_WhenNotEnabled_DoesNotCleanupWillRepeat(
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> settings,
        [Frozen] Mock<IMainDom> mainDom,
        [Frozen] Mock<IServerRoleAccessor> serverRoleAccessor,
        [Frozen] Mock<IRuntimeState> runtimeState,
        [Frozen] Mock<IContentVersionService> contentVersionService,
        [Frozen] Mock<IElementVersionService> elementVersionService,
        ContentVersionCleanupJob sut)
    {
        settings.Setup(x => x.CurrentValue).Returns(new ContentSettings
        {
            ContentVersionCleanupPolicy = new ContentVersionCleanupPolicySettings { EnableCleanup = false },
        });
        runtimeState.Setup(x => x.Level).Returns(RuntimeLevel.Run);
        mainDom.Setup(x => x.IsMainDom).Returns(true);
        serverRoleAccessor.Setup(x => x.CurrentServerRole).Returns(ServerRole.SchedulingPublisher);

        await sut.ExecuteAsync();

        contentVersionService.Verify(x => x.PerformContentVersionCleanup(It.IsAny<DateTime>()), Times.Never);
        elementVersionService.Verify(x => x.PerformContentVersionCleanup(It.IsAny<DateTime>()), Times.Never);
    }

    [Test]
    [AutoMoqData]
    public async Task ContentVersionCleanup_Enabled_DelegatesToCleanupService(
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> settings,
        [Frozen] Mock<IMainDom> mainDom,
        [Frozen] Mock<IServerRoleAccessor> serverRoleAccessor,
        [Frozen] Mock<IRuntimeState> runtimeState,
        [Frozen] Mock<IContentVersionService> contentVersionService,
        [Frozen] Mock<IElementVersionService> elementVersionService,
        ContentVersionCleanupJob sut)
    {
        settings.Setup(x => x.CurrentValue).Returns(new ContentSettings
        {
            ContentVersionCleanupPolicy = new ContentVersionCleanupPolicySettings { EnableCleanup = true },
        });

        runtimeState.Setup(x => x.Level).Returns(RuntimeLevel.Run);
        mainDom.Setup(x => x.IsMainDom).Returns(true);
        serverRoleAccessor.Setup(x => x.CurrentServerRole).Returns(ServerRole.SchedulingPublisher);

        await sut.ExecuteAsync();

        contentVersionService.Verify(x => x.PerformContentVersionCleanup(It.IsAny<DateTime>()), Times.Once);
        elementVersionService.Verify(x => x.PerformContentVersionCleanup(It.IsAny<DateTime>()), Times.Once);
    }

    private static readonly DateTime StartedAt = new(2026, 6, 1, 8, 0, 0, DateTimeKind.Utc);

    [Test]
    public async Task FirstRunAfterStartup_IsFull_EvenWhenAFullRunCompletedShortlyBefore()
    {
        var context = new JobContext();
        context.SetLastRuns(StartedAt.AddMinutes(-5));

        await context.RunAt(StartedAt.AddMinutes(1));

        context.AssertRuns(full: 1, incremental: 0);
    }

    [Test]
    public async Task RunsWithinADayOfAFullRun_AreIncrementalSinceThePreviousRun()
    {
        var context = new JobContext();
        await context.RunAt(StartedAt.AddMinutes(1));
        await context.RunAt(StartedAt.AddMinutes(61));
        await context.RunAt(StartedAt.AddMinutes(122));

        context.AssertRuns(full: 1, incremental: 2);
        context.DocumentVersions.Verify(x => x.PerformIncrementalContentVersionCleanup(StartedAt.AddMinutes(61), StartedAt.AddMinutes(122)), Times.Once);
        context.ElementVersions.Verify(x => x.PerformIncrementalContentVersionCleanup(StartedAt.AddMinutes(61), StartedAt.AddMinutes(122)), Times.Once);
    }

    [Test]
    public async Task RunADayAfterAFullRun_IsFull()
    {
        var context = new JobContext();
        await context.RunAt(StartedAt);
        await context.RunAt(StartedAt.AddHours(23));
        await context.RunAt(StartedAt.AddHours(24));

        context.AssertRuns(full: 2, incremental: 1);
    }

    [Test]
    public async Task FullRunByAnotherServerAfterStartup_IsNotRepeated()
    {
        var context = new JobContext();
        context.SetLastRuns(StartedAt.AddMinutes(1));

        await context.RunAt(StartedAt.AddMinutes(61));

        context.AssertRuns(full: 0, incremental: 1);
    }

    [Test]
    public async Task FullRunStoppedByTheCap_ContinuesAsAFullRun()
    {
        var context = new JobContext { MaxVersionsToDeletePerRun = 2, DeletedByFullRun = 2 };
        await context.RunAt(StartedAt);
        await context.RunAt(StartedAt.AddHours(1));
        context.DeletedByFullRun = 1;
        await context.RunAt(StartedAt.AddHours(2));
        await context.RunAt(StartedAt.AddHours(3));

        context.AssertRuns(full: 3, incremental: 1);
    }

    [Test]
    public async Task IncrementalRunStoppedByTheCap_IsRepeatedFromTheSameDate()
    {
        var context = new JobContext { MaxVersionsToDeletePerRun = 2, DeletedByIncrementalRun = 2 };
        await context.RunAt(StartedAt);
        await context.RunAt(StartedAt.AddHours(1));
        await context.RunAt(StartedAt.AddHours(2));

        context.DocumentVersions.Verify(x => x.PerformIncrementalContentVersionCleanup(StartedAt, StartedAt.AddHours(2)), Times.Once);
    }

    [Test]
    public async Task StoredRunDateInTheFuture_IsIgnored()
    {
        var context = new JobContext();
        context.SetLastRuns(StartedAt.AddYears(1));

        await context.RunAt(StartedAt.AddHours(1));

        context.AssertRuns(full: 1, incremental: 0);
    }

    private sealed class JobContext
    {
        private readonly Dictionary<string, string> _keyValues = [];
        private readonly Mock<TimeProvider> _timeProvider = new();
        private readonly ContentVersionCleanupJob _job;

        public JobContext()
        {
            var settings = new Mock<IOptionsMonitor<ContentSettings>>();
            settings.Setup(x => x.CurrentValue).Returns(() => new ContentSettings
            {
                ContentVersionCleanupPolicy = new ContentVersionCleanupPolicySettings { EnableCleanup = true, MaxVersionsToDeletePerRun = MaxVersionsToDeletePerRun },
            });

            var keyValueService = new Mock<IKeyValueService>();
            keyValueService.Setup(x => x.GetValue(It.IsAny<string>())).Returns((string key) => _keyValues.GetValueOrDefault(key));
            keyValueService.Setup(x => x.SetValue(It.IsAny<string>(), It.IsAny<string>())).Callback((string key, string value) => _keyValues[key] = value);

            DocumentVersions.Setup(x => x.PerformContentVersionCleanup(It.IsAny<DateTime>())).Returns(() => new ContentVersionMeta[DeletedByFullRun]);
            DocumentVersions.Setup(x => x.PerformIncrementalContentVersionCleanup(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(() => new ContentVersionMeta[DeletedByIncrementalRun]);
            ElementVersions.Setup(x => x.PerformContentVersionCleanup(It.IsAny<DateTime>())).Returns([]);
            ElementVersions.Setup(x => x.PerformIncrementalContentVersionCleanup(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);

            SetNow(StartedAt);
            _job = new ContentVersionCleanupJob(
                NullLogger<ContentVersionCleanupJob>.Instance,
                settings.Object,
                DocumentVersions.Object,
                ElementVersions.Object,
                keyValueService.Object,
                _timeProvider.Object);
        }

        public Mock<IContentVersionService> DocumentVersions { get; } = new();

        public Mock<IElementVersionService> ElementVersions { get; } = new();

        public int MaxVersionsToDeletePerRun { get; init; }

        public int DeletedByFullRun { get; set; }

        public int DeletedByIncrementalRun { get; set; }

        public Task RunAt(DateTime date)
        {
            SetNow(date);
            return _job.ExecuteAsync();
        }

        public void SetLastRuns(DateTime date)
        {
            foreach (var objectType in new[] { "Document", "Element" })
            {
                _keyValues[$"Umbraco.Core.ContentVersionCleanup.{objectType}.LastFullRun"] = date.ToString("O");
                _keyValues[$"Umbraco.Core.ContentVersionCleanup.{objectType}.LastRun"] = date.ToString("O");
            }
        }

        public void AssertRuns(int full, int incremental) => Assert.Multiple(() =>
        {
            DocumentVersions.Verify(x => x.PerformContentVersionCleanup(It.IsAny<DateTime>()), Times.Exactly(full));
            DocumentVersions.Verify(x => x.PerformIncrementalContentVersionCleanup(It.IsAny<DateTime>(), It.IsAny<DateTime>()), Times.Exactly(incremental));
        });

        private void SetNow(DateTime date) => _timeProvider.Setup(x => x.GetUtcNow()).Returns(new DateTimeOffset(date));
    }
}
