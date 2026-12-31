using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Infrastructure.BackgroundJobs;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Services;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

/// <summary>
/// Integration tests for <see cref="IDistributedJobService"/>.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DistributedJobServiceTests : UmbracoIntegrationTest
{
    private const string TestJobName = "TestDistributedJob";
    private const string AlignedTestJobName = "AlignedTestDistributedJob";

    private static readonly TimeSpan _testJobPeriod = TimeSpan.FromMinutes(5);

    // A long, clock-divisible period (boundaries on the hour) keeps the aligned tests robust against running
    // near a boundary — the chance of crossing a top-of-hour mid-test is negligible.
    private static readonly TimeSpan _alignedTestJobPeriod = TimeSpan.FromHours(1);
    private static readonly TimeSpan _testMaxExecutionTime = TimeSpan.FromMinutes(10);

    private IDistributedJobService DistributedJobService => GetRequiredService<IDistributedJobService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        // Register a test job and a clock-aligned test job
        builder.Services.AddSingleton<IDistributedBackgroundJob, TestDistributedJob>();
        builder.Services.AddSingleton<IDistributedBackgroundJob, AlignedTestDistributedJob>();

        // Configure settings with a known MaximumExecutionTime for testing
        builder.Services.PostConfigure<DistributedJobSettings>(options =>
        {
            options.MaximumExecutionTime = _testMaxExecutionTime;
        });
    }

    [Test]
    public async Task TryTakeRunnableAsync_JobIsDueAndNotRunning_ReturnsJob()
    {
        // Arrange - Ensure jobs are registered
        await DistributedJobService.EnsureJobsAsync();

        // Set the job's LastRun to be older than the period
        SetJobState(TestJobName, lastRun: DateTime.UtcNow - _testJobPeriod - TimeSpan.FromMinutes(1), isRunning: false);

        // Act
        var job = await DistributedJobService.TryTakeRunnableAsync();

        // Assert
        Assert.IsNotNull(job);
        Assert.AreEqual(TestJobName, job!.Name);

        // Verify the job is now marked as running
        var jobState = GetJobState(TestJobName);
        Assert.IsTrue(jobState.IsRunning);
    }

    [Test]
    public async Task TryTakeRunnableAsync_JobIsNotDue_ReturnsNull()
    {
        // Arrange - Ensure jobs are registered
        await DistributedJobService.EnsureJobsAsync();

        // Set the job's LastRun to be recent (not due yet)
        SetJobState(TestJobName, lastRun: DateTime.UtcNow, isRunning: false);

        // Act
        var job = await DistributedJobService.TryTakeRunnableAsync();

        // Assert
        Assert.IsNull(job);
    }

    [Test]
    public async Task TryTakeRunnableAsync_JobIsRunningAndNotTimedOut_ReturnsNull()
    {
        // Arrange - Ensure jobs are registered
        await DistributedJobService.EnsureJobsAsync();

        // Set the job as running with a recent LastAttemptedRun (not timed out)
        SetJobState(
            TestJobName,
            lastRun: DateTime.UtcNow - _testJobPeriod - TimeSpan.FromMinutes(1),
            isRunning: true,
            lastAttemptedRun: DateTime.UtcNow);

        // Act
        var job = await DistributedJobService.TryTakeRunnableAsync();

        // Assert - Should NOT pick up the job because it's running and hasn't timed out
        Assert.IsNull(job);
    }

    [Test]
    public async Task TryTakeRunnableAsync_JobIsRunningButTimedOut_ReturnsJob()
    {
        // Arrange - Ensure jobs are registered
        await DistributedJobService.EnsureJobsAsync();

        // Set the job as running but with LastAttemptedRun older than Period + MaxExecutionTime (timed out)
        var timedOutTime = DateTime.UtcNow - _testJobPeriod - _testMaxExecutionTime - TimeSpan.FromMinutes(1);
        SetJobState(
            TestJobName,
            lastRun: timedOutTime - TimeSpan.FromMinutes(1),
            isRunning: true,
            lastAttemptedRun: timedOutTime);

        // Act
        var job = await DistributedJobService.TryTakeRunnableAsync();

        // Assert - Should pick up the job because it has timed out (stale recovery)
        Assert.IsNotNull(job);
        Assert.AreEqual(TestJobName, job!.Name);
    }

    [Test]
    public async Task FinishAsync_MarksJobAsNotRunningAndUpdatesLastRun()
    {
        // Arrange - Ensure jobs are registered and take a job
        await DistributedJobService.EnsureJobsAsync();
        SetJobState(TestJobName, lastRun: DateTime.UtcNow - _testJobPeriod - TimeSpan.FromMinutes(1), isRunning: false);

        var job = await DistributedJobService.TryTakeRunnableAsync();
        Assert.IsNotNull(job);

        var beforeFinish = DateTime.UtcNow;

        // Act
        await DistributedJobService.FinishAsync(job!.Name);

        // Assert
        var jobState = GetJobState(TestJobName);
        Assert.IsFalse(jobState.IsRunning);
        Assert.GreaterOrEqual(jobState.LastRun, beforeFinish);
        Assert.GreaterOrEqual(jobState.LastAttemptedRun, beforeFinish);
    }

    [Test]
    public async Task EnsureJobsAsync_RegistersNewJobs()
    {
        // Act
        await DistributedJobService.EnsureJobsAsync();

        // Assert
        var jobState = GetJobState(TestJobName);
        Assert.IsNotNull(jobState);
        Assert.AreEqual(_testJobPeriod.Ticks, jobState.Period);
    }

    [Test]
    public async Task TryTakeRunnableAsync_MultipleJobsDue_ReturnsFirstDueJob()
    {
        // Arrange - Ensure jobs are registered
        await DistributedJobService.EnsureJobsAsync();

        // Set the job's LastRun to be older than the period
        SetJobState(TestJobName, lastRun: DateTime.UtcNow - _testJobPeriod - TimeSpan.FromMinutes(1), isRunning: false);

        // Act - Take the first job
        var job1 = await DistributedJobService.TryTakeRunnableAsync();
        Assert.IsNotNull(job1);

        // Act - Try to take another job (same job is now running, so should return null if no other jobs are due)
        var job2 = await DistributedJobService.TryTakeRunnableAsync();

        // Assert - Should be null because the only test job is now running
        Assert.IsNull(job2);
    }

    [Test]
    public async Task TryTakeRunnableAsync_JobRunningJustBeforeTimeout_ReturnsNull()
    {
        // Arrange - Ensure jobs are registered
        await DistributedJobService.EnsureJobsAsync();

        // Set the job as running with LastAttemptedRun just slightly before the timeout threshold
        // This tests the boundary condition
        var justBeforeTimeout = DateTime.UtcNow - _testJobPeriod - _testMaxExecutionTime + TimeSpan.FromSeconds(30);
        SetJobState(
            TestJobName,
            lastRun: justBeforeTimeout - _testJobPeriod,
            isRunning: true,
            lastAttemptedRun: justBeforeTimeout);

        // Act
        var job = await DistributedJobService.TryTakeRunnableAsync();

        // Assert - Should NOT pick up because it hasn't quite timed out yet
        Assert.IsNull(job);
    }

    [Test]
    public async Task EnsureJobsAsync_KeepsJobsNotRegisteredOnThisServer()
    {
        // Arrange - A job registered only by another server sharing the database, such as a newer release.
        await DistributedJobService.EnsureJobsAsync();
        const string otherServerJobName = "OtherServerJob";
        InsertJob(otherServerJobName, TimeSpan.FromHours(1));

        // Act
        await DistributedJobService.EnsureJobsAsync();

        // Assert
        Assert.IsNotNull(GetJobStateOrDefault(TestJobName));
        Assert.IsNotNull(GetJobStateOrDefault(otherServerJobName));
    }

    [Test]
    public async Task TryTakeRunnableAsync_DueJobNotRegisteredOnThisServer_IsNotTaken()
    {
        // Arrange - Only a job registered by another server sharing the database is due.
        await DistributedJobService.EnsureJobsAsync();
        SetJobState(TestJobName, lastRun: DateTime.UtcNow, isRunning: false);
        SetJobState(AlignedTestJobName, lastRun: DateTime.UtcNow, isRunning: false);
        const string otherServerJobName = "OtherServerJob";
        InsertJob(otherServerJobName, _testJobPeriod);
        SetJobState(otherServerJobName, lastRun: DateTime.UtcNow - _testJobPeriod - TimeSpan.FromMinutes(1), isRunning: false);

        // Act
        var job = await DistributedJobService.TryTakeRunnableAsync();

        // Assert - The job is left for the server that registers it, rather than marked as running.
        Assert.IsNull(job);
        Assert.IsFalse(GetJobState(otherServerJobName).IsRunning);
    }

    [Test]
    public async Task EnsureJobsAsync_UpdatesJobPeriodWhenChanged()
    {
        // Arrange - First ensure job is registered
        await DistributedJobService.EnsureJobsAsync();

        // Manually change the period in the database to simulate a mismatch
        var originalPeriod = _testJobPeriod;
        var differentPeriod = TimeSpan.FromHours(99);
        UpdateJobPeriod(TestJobName, differentPeriod);

        // Verify the period was changed
        var beforeUpdate = GetJobState(TestJobName);
        Assert.AreEqual(differentPeriod.Ticks, beforeUpdate.Period);

        // Act - EnsureJobsAsync should update the period back to the registered value
        await DistributedJobService.EnsureJobsAsync();

        // Assert - Period should be restored to the registered value
        var afterUpdate = GetJobState(TestJobName);
        Assert.AreEqual(originalPeriod.Ticks, afterUpdate.Period);
    }

    [Test]
    public async Task EnsureJobsAsync_IsIdempotent()
    {
        // Act - Call EnsureJobsAsync multiple times
        await DistributedJobService.EnsureJobsAsync();
        var afterFirst = GetJobState(TestJobName);

        await DistributedJobService.EnsureJobsAsync();
        var afterSecond = GetJobState(TestJobName);

        await DistributedJobService.EnsureJobsAsync();
        var afterThird = GetJobState(TestJobName);

        // Assert - Job should still exist with same properties
        Assert.AreEqual(afterFirst.Id, afterSecond.Id);
        Assert.AreEqual(afterSecond.Id, afterThird.Id);
        Assert.AreEqual(_testJobPeriod.Ticks, afterThird.Period);
    }

    [Test]
    public async Task TryTakeRunnableAsync_AlignedJobBoundaryPassedSinceLastRun_ReturnsJob()
    {
        // Arrange
        await DistributedJobService.EnsureJobsAsync();

        // A 1-hour-aligned job whose last run was two hours ago: at least one top-of-hour boundary has passed since.
        SetJobState(AlignedTestJobName, lastRun: DateTime.UtcNow - TimeSpan.FromHours(2), isRunning: false);

        // Act
        var job = await DistributedJobService.TryTakeRunnableAsync();

        // Assert - only the aligned job is due (all other jobs were just seeded with LastRun = now)
        Assert.IsNotNull(job);
        Assert.AreEqual(AlignedTestJobName, job!.Name);
    }

    [Test]
    public async Task TryTakeRunnableAsync_AlignedJobNoBoundarySinceLastRun_ReturnsNull()
    {
        // Arrange
        await DistributedJobService.EnsureJobsAsync();

        // Last run is set slightly in the future so the most recent clock boundary is guaranteed to be before it,
        // even if the wall clock crosses a top-of-hour between here and the poll (avoids a boundary race).
        SetJobState(AlignedTestJobName, lastRun: DateTime.UtcNow.AddMinutes(1), isRunning: false);

        // Act
        var job = await DistributedJobService.TryTakeRunnableAsync();

        // Assert
        Assert.IsNull(job);
    }

    private void SetJobState(string jobName, DateTime lastRun, bool isRunning, DateTime? lastAttemptedRun = null)
    {
        using var scope = ScopeProvider.CreateScope();
        var sql = ScopeAccessor.AmbientScope!.SqlContext.Sql()
            .Update<DistributedJobDto>(u => u
                .Set(x => x.LastRun, lastRun)
                .Set(x => x.IsRunning, isRunning)
                .Set(x => x.LastAttemptedRun, lastAttemptedRun ?? lastRun))
            .Where<DistributedJobDto>(x => x.Name == jobName);

        ScopeAccessor.AmbientScope.Database.Execute(sql);
        scope.Complete();
    }

    private void InsertJob(string jobName, TimeSpan period)
    {
        using var scope = ScopeProvider.CreateScope();
        var dto = new DistributedJobDto
        {
            Name = jobName,
            Period = period.Ticks,
            LastRun = DateTime.UtcNow,
            IsRunning = false,
            LastAttemptedRun = DateTime.UtcNow,
        };
        ScopeAccessor.AmbientScope!.Database.Insert(dto);
        scope.Complete();
    }

    private void UpdateJobPeriod(string jobName, TimeSpan period)
    {
        using var scope = ScopeProvider.CreateScope();
        var sql = ScopeAccessor.AmbientScope!.SqlContext.Sql()
            .Update<DistributedJobDto>(u => u.Set(x => x.Period, period.Ticks))
            .Where<DistributedJobDto>(x => x.Name == jobName);

        ScopeAccessor.AmbientScope.Database.Execute(sql);
        scope.Complete();
    }

    private DistributedJobDto GetJobState(string jobName)
    {
        using var scope = ScopeProvider.CreateScope();
        var sql = ScopeAccessor.AmbientScope!.SqlContext.Sql()
            .Select<DistributedJobDto>()
            .From<DistributedJobDto>()
            .Where<DistributedJobDto>(x => x.Name == jobName);

        var result = ScopeAccessor.AmbientScope.Database.Single<DistributedJobDto>(sql);
        scope.Complete();
        return result;
    }

    private DistributedJobDto? GetJobStateOrDefault(string jobName)
    {
        using var scope = ScopeProvider.CreateScope();
        var sql = ScopeAccessor.AmbientScope!.SqlContext.Sql()
            .Select<DistributedJobDto>()
            .From<DistributedJobDto>()
            .Where<DistributedJobDto>(x => x.Name == jobName);

        var result = ScopeAccessor.AmbientScope.Database.FirstOrDefault<DistributedJobDto>(sql);
        scope.Complete();
        return result;
    }

    /// <summary>
    /// A simple test implementation of <see cref="IDistributedBackgroundJob"/>.
    /// </summary>
    private sealed class TestDistributedJob : IDistributedBackgroundJob
    {
        public string Name => TestJobName;

        public TimeSpan Period => _testJobPeriod;

        public Task ExecuteAsync() => Task.CompletedTask;
    }

    /// <summary>
    /// A clock-aligned test implementation of <see cref="IDistributedBackgroundJob"/>.
    /// </summary>
    private sealed class AlignedTestDistributedJob : IDistributedBackgroundJob
    {
        public string Name => AlignedTestJobName;

        public TimeSpan Period => _alignedTestJobPeriod;

        public bool AlignToClock => true;

        public Task ExecuteAsync() => Task.CompletedTask;
    }
}
