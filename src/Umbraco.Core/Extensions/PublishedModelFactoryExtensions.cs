// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Core.Models.PublishedContent;

namespace Umbraco.Extensions;

/// <summary>
///     Provides extension methods for <see cref="IPublishedModelFactory" />.
/// </summary>
public static class PublishedModelFactoryExtensions
{
    /// <summary>
    ///     Returns true if the current <see cref="IPublishedModelFactory" /> is an implementation of
    ///     <see cref="IAutoPublishedModelFactory" /> and is enabled
    /// </summary>
    public static bool IsLiveFactoryEnabled(this IPublishedModelFactory factory)
    {
        if (factory is IAutoPublishedModelFactory liveFactory)
        {
            return liveFactory.Enabled;
        }

        // if it's not ILivePublishedModelFactory we know we're not using a live factory
        return false;
    }

    /// <summary>
    ///     Sets a flag to reset the ModelsBuilder models if the <see cref="IPublishedModelFactory" /> is
    ///     <see cref="IAutoPublishedModelFactory" />
    /// </summary>
    /// <remarks>
    ///     This does not recompile the InMemory models, only sets a flag to tell models builder to recompile when they are
    ///     requested.
    ///     <para>
    ///         With an <see cref="IAutoPublishedModelFactory" /> the action always runs synchronously, because it runs
    ///         under the <see cref="IAutoPublishedModelFactory.SyncRoot" /> monitor. A monitor is owned by a thread, so
    ///         nothing can be awaited while it is held.
    ///     </para>
    /// </remarks>
    /// <param name="factory">The published model factory.</param>
    /// <param name="action">
    ///     The action to run after the reset. Its argument tells whether it can await; if not, the returned task must
    ///     already have completed.
    /// </param>
    /// <param name="useAsync">Whether the caller can await the action.</param>
    /// <returns>A task that represents the operation.</returns>
    internal static Task WithSafeLiveFactoryResetAsync(this IPublishedModelFactory factory, Func<bool, Task> action, bool useAsync)
    {
        if (factory is not IAutoPublishedModelFactory liveFactory)
        {
            return action(useAsync);
        }

        lock (liveFactory.SyncRoot)
        {
            liveFactory.Reset();

            return action(false);
        }
    }
}
