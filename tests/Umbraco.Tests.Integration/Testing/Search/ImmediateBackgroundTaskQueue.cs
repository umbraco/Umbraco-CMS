using Umbraco.Cms.Core.HostedServices;

namespace Umbraco.Cms.Tests.Integration.Testing.Search;

// Runs queued work items inline so search indexing is synchronous within a test.
// The caller blocks until the work item is done, so it runs on the thread pool: its continuations could never run on the
// test's own synchronization context while that thread is blocked.
internal class ImmediateBackgroundTaskQueue : IBackgroundTaskQueue
{
    public void QueueBackgroundWorkItem(Func<CancellationToken, Task> workItem)
        => Task.Run(() => workItem(CancellationToken.None)).GetAwaiter().GetResult();

    public Task<Func<CancellationToken, Task>?> DequeueAsync(CancellationToken cancellationToken)
        => throw new NotImplementedException($"${nameof(ImmediateBackgroundTaskQueue)} should execute background jobs immediately, so {nameof(DequeueAsync)} is not implemented.");
}
