using System.Runtime.CompilerServices;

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
    /// <returns>An awaitable for the task when <paramref name="useAsync" /> is <c>true</c>; otherwise, a completed one.</returns>
    /// <remarks>
    ///     An implementation that applies this to everything it awaits has always completed when it returns to a
    ///     synchronous caller, so it needs no other thread to continue on.
    /// </remarks>
    public static ConfiguredTaskAwaitable BlockUnless(this Task task, bool useAsync)
    {
        if (useAsync)
        {
            return task.ConfigureAwait(false);
        }

        task.GetAwaiter().GetResult();
        return Task.CompletedTask.ConfigureAwait(false);
    }
}
