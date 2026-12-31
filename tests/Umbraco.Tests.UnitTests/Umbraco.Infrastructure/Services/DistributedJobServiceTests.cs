// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Data;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Infrastructure.BackgroundJobs;
using Umbraco.Cms.Infrastructure.Models;
using Umbraco.Cms.Infrastructure.Persistence.Repositories;
using Umbraco.Cms.Infrastructure.Services.Implement;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Services;

/// <summary>
///     Unit tests for <see cref="DistributedJobService" />.
/// </summary>
/// <remarks>
///     Covers <see cref="DistributedJobService.IsDue" />, which decides when a distributed background job is runnable —
///     both the default drift-from-completion behaviour and the opt-in clock-aligned behaviour — and how jobs registered
///     with the same name are handled.
/// </remarks>
[TestFixture]
public class DistributedJobServiceTests
{
    private const string SharedJobName = "SharedNameJob";

    // 2026-01-01 10:00:00 UTC sits exactly on a 10-second clock boundary (anchored at the epoch).
    private static readonly DateTime _onBoundary = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    private static DistributedBackgroundJobModel Job(TimeSpan period, DateTime lastRun)
        => new() { Name = "Test", Period = period, LastRun = lastRun };

    [Test]
    public void Can_Run_NonAligned_Job_When_Period_Has_Elapsed_Since_Last_Run()
    {
        DateTime now = _onBoundary;
        var job = Job(TimeSpan.FromMinutes(1), now.AddSeconds(-61));

        Assert.IsTrue(DistributedJobService.IsDue(job, now, aligned: false));
    }

    [Test]
    public void Cannot_Run_NonAligned_Job_Before_Period_Has_Elapsed()
    {
        DateTime now = _onBoundary;
        var job = Job(TimeSpan.FromMinutes(1), now.AddSeconds(-59));

        Assert.IsFalse(DistributedJobService.IsDue(job, now, aligned: false));
    }

    [Test]
    public void Can_Run_Aligned_Job_When_A_Boundary_Has_Passed_Since_Last_Run()
    {
        // now is on the :00 boundary, last run was 5s earlier (within the previous period).
        var job = Job(TimeSpan.FromSeconds(10), _onBoundary.AddSeconds(-5));

        Assert.IsTrue(DistributedJobService.IsDue(job, _onBoundary, aligned: true));
    }

    [Test]
    public void Cannot_Run_Aligned_Job_Between_Boundaries()
    {
        // Ran on the :00 boundary; at :07 the most recent boundary is still :00 -> not due until :10.
        var job = Job(TimeSpan.FromSeconds(10), _onBoundary);

        Assert.IsFalse(DistributedJobService.IsDue(job, _onBoundary.AddSeconds(7), aligned: true));
    }

    [Test]
    public void Can_Run_Aligned_Job_At_The_Next_Boundary()
    {
        var job = Job(TimeSpan.FromSeconds(10), _onBoundary);

        Assert.IsTrue(DistributedJobService.IsDue(job, _onBoundary.AddSeconds(10), aligned: true));
    }

    [Test]
    public void Cannot_Run_Aligned_Job_On_Boundary_Missed_During_Overrun()
    {
        // A run that started on the :00 boundary overran and finished at :15 (period is 10s).
        var job = Job(TimeSpan.FromSeconds(10), _onBoundary.AddSeconds(15));

        // At :18 the most recent boundary (:10) is before the finish (:15) -> not due (no back-to-back catch-up).
        Assert.IsFalse(DistributedJobService.IsDue(job, _onBoundary.AddSeconds(18), aligned: true));
    }

    [Test]
    public void Can_Run_Aligned_Job_At_First_Boundary_After_Overrun()
    {
        // A run that started on the :00 boundary overran and finished at :15 (period is 10s).
        var job = Job(TimeSpan.FromSeconds(10), _onBoundary.AddSeconds(15));

        // At :20 a fresh boundary has passed after the finish -> due.
        Assert.IsTrue(DistributedJobService.IsDue(job, _onBoundary.AddSeconds(20), aligned: true));
    }

    [Test]
    public void Can_Run_Aligned_Job_With_Zero_Period_Without_Dividing_By_Zero()
    {
        // A non-positive period must not divide by zero; alignment falls back to the drift rule (LastRun < now - period).
        var job = Job(TimeSpan.Zero, _onBoundary.AddSeconds(-5));

        Assert.IsTrue(DistributedJobService.IsDue(job, _onBoundary, aligned: true));
    }

    [Test]
    public void Can_Construct_With_Jobs_Sharing_A_Name()
        => Assert.DoesNotThrow(() => CreateService(Mock.Of<IDistributedJobRepository>(), new FirstSharedNameJob(), new SecondSharedNameJob()));

    [Test]
    public async Task Can_Register_Jobs_Sharing_A_Name_Once_With_The_First_Registration()
    {
        var repository = new Mock<IDistributedJobRepository>();
        repository.Setup(x => x.GetAll()).Returns([]);
        var added = new List<DistributedBackgroundJobModel>();
        repository
            .Setup(x => x.Add(It.IsAny<IEnumerable<DistributedBackgroundJobModel>>()))
            .Callback<IEnumerable<DistributedBackgroundJobModel>>(added.AddRange);
        DistributedJobService service = CreateService(repository.Object, new FirstSharedNameJob(), new SecondSharedNameJob());

        await service.EnsureJobsAsync();

        Assert.AreEqual(1, added.Count);
        Assert.AreEqual(SharedJobName, added[0].Name);
        Assert.AreEqual(FirstSharedNameJob.JobPeriod, added[0].Period);
    }

    [Test]
    public async Task Can_Take_The_First_Registration_Of_Jobs_Sharing_A_Name()
    {
        var repository = new Mock<IDistributedJobRepository>();
        repository
            .Setup(x => x.GetAll())
            .Returns([new DistributedBackgroundJobModel { Name = SharedJobName, Period = FirstSharedNameJob.JobPeriod, LastRun = DateTime.UtcNow.AddDays(-1) }]);
        DistributedJobService service = CreateService(repository.Object, new FirstSharedNameJob(), new SecondSharedNameJob());

        IDistributedBackgroundJob? job = await service.TryTakeRunnableAsync();

        Assert.IsInstanceOf<FirstSharedNameJob>(job);
    }

    private static DistributedJobService CreateService(IDistributedJobRepository repository, params IDistributedBackgroundJob[] jobs)
    {
        var scopeProvider = new Mock<ICoreScopeProvider>();
        scopeProvider
            .Setup(x => x.CreateCoreScope(
                It.IsAny<IsolationLevel>(),
                It.IsAny<RepositoryCacheMode>(),
                It.IsAny<IEventDispatcher?>(),
                It.IsAny<IScopedNotificationPublisher?>(),
                It.IsAny<bool?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(Mock.Of<ICoreScope>());

        return new DistributedJobService(
            scopeProvider.Object,
            repository,
            jobs,
            NullLogger<DistributedJobService>.Instance,
            Options.Create(new DistributedJobSettings()));
    }

    private sealed class FirstSharedNameJob : IDistributedBackgroundJob
    {
        public static readonly TimeSpan JobPeriod = TimeSpan.FromMinutes(5);

        public string Name => SharedJobName;

        public TimeSpan Period => JobPeriod;

        public Task ExecuteAsync() => Task.CompletedTask;
    }

    private sealed class SecondSharedNameJob : IDistributedBackgroundJob
    {
        public string Name => SharedJobName;

        public TimeSpan Period => TimeSpan.FromMinutes(10);

        public Task ExecuteAsync() => Task.CompletedTask;
    }
}
