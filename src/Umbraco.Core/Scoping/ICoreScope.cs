using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;

namespace Umbraco.Cms.Core.Scoping;

/// <summary>
///     Represents a scope.
/// </summary>
/// <remarks>
///     In asynchronous code, dispose the scope with <c>await using</c>, so the outermost scope publishes its scoped
///     notifications asynchronously. Disposing it synchronously publishes them synchronously, blocking on asynchronous
///     notification handlers.
/// </remarks>
public interface ICoreScope : IDisposable, IAsyncDisposable, IInstanceIdentifiable
{
    /// <summary>
    /// Gets the distance from the root scope.
    /// </summary>
    /// <remarks>
    /// A zero represents a root scope, any value greater than zero represents a child scope.
    /// </remarks>
    int Depth => -1;

    /// <summary>
    ///     Gets the locking mechanism for this scope.
    /// </summary>
    ILockingMechanism Locks { get; }

    /// <summary>
    ///     Gets the scope notification publisher.
    /// </summary>
    IScopedNotificationPublisher Notifications { get; }

    /// <summary>
    ///     Gets the repositories cache mode.
    /// </summary>
    RepositoryCacheMode RepositoryCacheMode { get; }

    /// <summary>
    ///     Gets the scope isolated cache.
    /// </summary>
    IsolatedCaches IsolatedCaches { get; }

    /// <summary>
    ///     Completes the scope.
    /// </summary>
    /// <returns>A value indicating whether the scope has been successfully completed.</returns>
    /// <remarks>Can return false if any child scope has not completed.</remarks>
    bool Complete();

    /// <summary>
    ///     Read-locks some lock objects.
    /// </summary>
    /// <param name="lockIds">Array of lock object identifiers.</param>
    void ReadLock(params int[] lockIds);

    /// <summary>
    ///     Write-locks some lock objects.
    /// </summary>
    /// <param name="lockIds">Array of object identifiers.</param>
    void WriteLock(params int[] lockIds);

    /// <summary>
    ///     Write-locks some lock objects.
    /// </summary>
    /// <param name="timeout">The database timeout.</param>
    /// <param name="lockId">The lock object identifier.</param>
    void WriteLock(TimeSpan timeout, int lockId);

    /// <summary>
    ///     Read-locks some lock objects.
    /// </summary>
    /// <param name="timeout">The database timeout.</param>
    /// <param name="lockId">The lock object identifier.</param>
    void ReadLock(TimeSpan timeout, int lockId);

    /// <summary>
    ///     Eagerly acquires write locks on the specified lock objects.
    /// </summary>
    /// <param name="lockIds">Array of lock object identifiers.</param>
    void EagerWriteLock(params int[] lockIds);

    /// <summary>
    ///     Eagerly acquires a write lock on a lock object with a timeout.
    /// </summary>
    /// <param name="timeout">The database timeout.</param>
    /// <param name="lockId">The lock object identifier.</param>
    void EagerWriteLock(TimeSpan timeout, int lockId);

    /// <summary>
    ///     Eagerly acquires a read lock on a lock object with a timeout.
    /// </summary>
    /// <param name="timeout">The database timeout.</param>
    /// <param name="lockId">The lock object identifier.</param>
    void EagerReadLock(TimeSpan timeout, int lockId);

    /// <summary>
    ///     Eagerly acquires read locks on the specified lock objects.
    /// </summary>
    /// <param name="lockIds">Array of lock object identifiers.</param>
    void EagerReadLock(params int[] lockIds);

    /// <summary>
    ///     Disposes the scope, publishing any pending scoped notifications asynchronously when the implementation supports it.
    /// </summary>
    /// <returns>A task that represents the asynchronous dispose operation.</returns>
    // TODO (V20): Remove the default implementation.
    ValueTask IAsyncDisposable.DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
