namespace Umbraco.Cms.Core.Cache;

/// <summary>
///     Lets a cache refresher share one implementation, and so one order of steps, between its synchronous and
///     asynchronous methods.
/// </summary>
internal static class CacheRefresherTaskExtensions
{
    /// <summary>
    ///     Blocks until the task has completed, unless the caller can await it.
    /// </summary>
    /// <param name="task">The task.</param>
    /// <param name="useAsync">Whether the caller can await the task.</param>
    /// <returns>The task when <paramref name="useAsync" /> is <c>true</c>; otherwise, a completed task.</returns>
    /// <remarks>
    ///     An implementation that applies this to everything it awaits has always completed when it returns to a
    ///     synchronous caller, so it needs no other thread to continue on.
    /// </remarks>
    public static Task BlockUnless(this Task task, bool useAsync)
    {
        if (useAsync)
        {
            return task;
        }

        task.GetAwaiter().GetResult();
        return Task.CompletedTask;
    }
}
